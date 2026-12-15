// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Text;
using Gaeco.Boilerplate.Api.Platform;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Gaeco.Graph.Contracts;
using Gaeco.UseCase.Contracts;

namespace Gaeco.Boilerplate.Api.Reading.Own;

/// <summary>
/// The app's own reader of the use case topic and of the state topics of its assigned use cases, with the
/// standard Kafka client: the Robust reading profile of the platform guide (03, "Reading profiles").
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>One consumer group subscribes to the use case topic and to the pattern of the state topics. The
/// broker shows the app's login only the state topics of its assigned use cases, and Kafka looks at the
/// topic list again every 30 s: a use case assigned later is read from then on, one withdrawn is
/// revoked and hidden, its rows stay until the use case is deleted.</item>
/// <item>The read position and the topic id are saved in the app's database with the rows. When a topic
/// is assigned, it is read on from there, or anew from its start: no position, another topic id (the
/// topic was recreated), a position outside the partition, or unread messages older than the
/// tombstone retention.</item>
/// <item>The consumer group's committed offset is for monitoring only; the reader never resumes from it.</item>
/// <item>Idle, the reader waits in Kafka's fetch: no timer, no database query.</item>
/// </list>
/// </remarks>
internal sealed class OwnGraphConsumer : BackgroundService
{
    /// <summary>At most this many messages, or <see cref="MaxChunkBytes"/>, are applied in one transaction.</summary>
    private const int MaxChunk = 2000;
    private const int MaxChunkBytes = 16 * 1024 * 1024;
    private const int FetchWaitMs = 5000;

    /// <summary><c>delete.retention.ms</c> of the state and use case topics: 7 days.</summary>
    private static readonly TimeSpan DeleteRetention = TimeSpan.FromDays(7);

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30) + TimeSpan.FromMilliseconds(FetchWaitMs);
    private static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(60);

    private readonly KafkaSettings _kafka;
    private readonly OwnGraphFeed _feed;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OwnGraphConsumer> _logger;
    private readonly KafkaConnectionLog _connection;

    /// <summary>The topics the reader reads now, by name; changed inside the poll by the rebalance handlers.</summary>
    private readonly Dictionary<string, TopicState> _topics = new(StringComparer.Ordinal);

    /// <summary>Topics assigned at their end: caught up after the poll.</summary>
    private readonly List<TopicState> _assignedAtEnd = [];

    private IAdminClient? _admin;
    private Exception? _assignFailed;
    private bool _joined;
    private int _failures;

    public OwnGraphConsumer(KafkaSettings kafka, OwnGraphFeed feed, IServiceScopeFactory scopes, ILogger<OwnGraphConsumer> logger)
    {
        _kafka = kafka;
        _feed = feed;
        _scopes = scopes;
        _logger = logger;
        _connection = new KafkaConnectionLog(logger, kafka.Id("graph"));
    }

    private sealed class TopicState(string name, long next, bool rebuilding, bool messagesRead)
    {
        public string Name { get; } = name;
        public long Next { get; set; } = next;
        public bool Rebuilding { get; set; } = rebuilding;

        /// <summary>A message was read while the topic is read anew; an empty topic never replaces rows.</summary>
        public bool MessagesRead { get; set; } = messagesRead;

        public bool AtEnd { get; set; }
    }

    // The Kafka client blocks: a thread of its own.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Run(async () =>
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // 1, 2, 4 ... 60 s while restarts follow each other.
                var delay = TimeSpan.FromSeconds(Math.Min(MaxDelay.TotalSeconds, Math.Pow(2, Math.Min(_failures++, 6))));
                _feed.Restarting();
                _logger.LogError(ex, "The own graph reader failed ({Error}); restarting in {Delay} s.", ex.Message, delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken);
            }
        }
    }, stoppingToken);

    private async Task ConsumeAsync(CancellationToken ct)
    {
        _topics.Clear();
        _assignedAtEnd.Clear();
        (_assignFailed, _joined) = (null, false);

        var config = new ConsumerConfig();
        _kafka.ApplyLogin(config);
        config.BootstrapServers = _kafka.Address;
        config.GroupId = _kafka.Id("graph");
        config.ClientId = config.GroupId;
        config.IsolationLevel = IsolationLevel.ReadCommitted;
        // The position comes from the database; a position outside the partition is an error, not a jump.
        config.AutoOffsetReset = AutoOffsetReset.Error;
        config.EnablePartitionEof = true;
        // The offset is stored after the save and committed to the group for monitoring only.
        config.EnableAutoOffsetStore = false;
        config.EnableAutoCommit = true;
        config.FetchWaitMaxMs = FetchWaitMs;
        config.FetchQueueBackoffMs = 0;
        config.PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky;
        // Kafka's own look at the topic list finds use cases assigned or withdrawn (librdkafka's default is 5 min).
        config.TopicMetadataRefreshIntervalMs = 30_000;
        // Bounded buffers: memory over throughput.
        config.FetchMaxBytes = 16 * 1024 * 1024;
        config.MaxPartitionFetchBytes = 4 * 1024 * 1024;
        config.QueuedMaxMessagesKbytes = 32 * 1024;

        using var consumer = new ConsumerBuilder<string?, byte[]?>(config)
            .SetLogHandler(_connection.OnLog)
            .SetErrorHandler(_connection.OnError)
            .SetPartitionsAssignedHandler(OnAssigned)
            .SetPartitionsRevokedHandler((_, partitions) => OnRevoked(partitions.Select(p => p.TopicPartition)))
            .SetPartitionsLostHandler((_, partitions) => OnRevoked(partitions.Select(p => p.TopicPartition)))
            .Build();
        try
        {
            // On the consumer's own connection and login: the topic list and topic ids, only when topics are assigned.
            using var admin = new DependentAdminClientBuilder(consumer.Handle).Build();
            _admin = admin;
            // Nothing visible to assign: the group would call no handler.
            if (!admin.GetMetadata(RequestTimeout).Topics.Any(t => t.Error.Code == ErrorCode.NoError && IsRead(t.Topic)))
                _feed.SetListed();
            _connection.Reachable();
            consumer.Subscribe([UseCaseTopics.UseCases, GraphTopics.CurrentPattern]);
            await ReadAsync(consumer, ct);
        }
        finally
        {
            _admin = null;
            consumer.Close();
        }
    }

    private async Task ReadAsync(IConsumer<string?, byte[]?> consumer, CancellationToken ct)
    {
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            ConsumeResult<string?, byte[]?>? first;
            try
            {
                // A local wait on the client's queue; the broker answers the fetch as soon as data arrives.
                first = consumer.Consume(TimeSpan.FromSeconds(1));
            }
            catch (ConsumeException ex) when (!ex.Error.IsFatal)
            {
                OnConsumeError(ex);
                continue;
            }
            await AfterRebalanceAsync(consumer, ct);
            if (first is null)
                continue;

            _connection.Reachable();
            if (!first.IsPartitionEOF)
            {
                var (chunk, eof, error) = ReadChunk(consumer, first);
                chunk.RemoveAll(r => r.Partition.Value != 0 || !_topics.ContainsKey(r.Topic));
                if (chunk.Count > 0)
                {
                    foreach (var topic in await ApplyAsync(consumer, chunk, ct))
                    {
                        // The end event comes only with the next, empty fetch answer; the fetched end tells now.
                        if (topic.Name != eof?.Topic && FetchedEnd(consumer, topic.Name) is { } end)
                            await AtEndAsync(consumer, topic, end, ct);
                    }
                }
                if (error is not null)
                {
                    OnConsumeError(error);
                    continue;
                }
                first = eof;
            }
            if (first is not null && first.Partition.Value == 0 && _topics.TryGetValue(first.Topic, out var atEnd))
                await AtEndAsync(consumer, atEnd, first.Offset.Value, ct);
        }
    }

    /// <summary>The use case topic and the state topics are read; partition 0 only, as they have one.</summary>
    private static bool IsRead(string topic) => topic == UseCaseTopics.UseCases || GraphTopics.TryParseCurrent(topic, out _);

    /// <summary>
    /// The group assigned topics (inside the poll): the start position of each from the database. If one
    /// cannot be set, every partition starts at its end and the reader starts over after the poll.
    /// </summary>
    private IEnumerable<TopicPartitionOffset> OnAssigned(IConsumer<string?, byte[]?> consumer, List<TopicPartition> partitions)
    {
        var read = partitions.Where(p => p.Partition.Value == 0 && IsRead(p.Topic)).ToList();
        var positions = new Dictionary<TopicPartition, TopicPartitionOffset>();
        if (read.Count > 0 && _assignFailed is null)
        {
            try
            {
                positions = StartPositionsAsync(consumer, read).GetAwaiter().GetResult();
                _connection.Reachable();
            }
            catch (Exception ex)
            {
                _assignFailed = ex;
            }
        }
        if (!_joined)
        {
            // The first assignment after a (re)start holds every topic the reader reads now.
            _joined = true;
            _feed.RetainOnly(_topics.Keys);
        }
        _feed.SetListed();
        return partitions.Select(p => positions.GetValueOrDefault(p) ?? new TopicPartitionOffset(p, Offset.End));
    }

    private void OnRevoked(IEnumerable<TopicPartition> partitions)
    {
        foreach (var partition in partitions.Where(p => p.Partition.Value == 0 && _topics.Remove(p.Topic)))
        {
            _logger.LogInformation("The own graph reader no longer reads {Topic}; the rows of its use case stay hidden.", partition.Topic);
            _feed.Remove(partition.Topic);
        }
    }

    private async Task<Dictionary<TopicPartition, TopicPartitionOffset>> StartPositionsAsync(IConsumer<string?, byte[]?> consumer, List<TopicPartition> partitions)
    {
        var described = await _admin!.DescribeTopicsAsync(
            TopicCollection.OfTopicNames(partitions.Select(p => p.Topic)), new DescribeTopicsOptions { RequestTimeout = RequestTimeout });
        var topicIds = described.TopicDescriptions.ToDictionary(d => d.Name, d => d.TopicId?.ToString(), StringComparer.Ordinal);
        // Per partition the first offset of a message younger than the tombstone retention; none if all are older.
        var since = new Timestamp(DateTimeOffset.UtcNow - DeleteRetention);
        var retainedFrom = consumer.OffsetsForTimes(partitions.Select(p => new TopicPartitionTimestamp(p, since)), RequestTimeout)
            .ToDictionary(o => o.TopicPartition, o => o.Offset.IsSpecial ? (long?)null : o.Offset.Value);

        await using var scope = _scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<OwnGraphStore>();
        var positions = new Dictionary<TopicPartition, TopicPartitionOffset>();
        var assigned = new List<(TopicState Topic, long High)>();
        foreach (var partition in partitions)
        {
            var offsets = consumer.QueryWatermarkOffsets(partition, RequestTimeout);
            if (offsets.Low.IsSpecial || offsets.High.IsSpecial)
                throw new InvalidOperationException($"The offsets of {partition.Topic} cannot be read.");
            var (low, high) = (offsets.Low.Value, offsets.High.Value);
            var checkpoint = await store.CheckpointAsync(partition.Topic, CancellationToken.None);
            var topicId = topicIds.GetValueOrDefault(partition.Topic);
            TopicState topic;
            if (ReadAnewBecause(checkpoint, topicId, low, high, retainedFrom[partition] ?? high) is { } reason)
            {
                _logger.LogInformation("Reading {Topic} anew from its start: {Reason}.", partition.Topic, reason);
                await store.StartRebuildAsync(partition.Topic, topicId, low, CancellationToken.None);
                topic = new TopicState(partition.Topic, low, rebuilding: true, messagesRead: false);
            }
            else
            {
                // A rebuild that moved past the start has read messages.
                topic = new TopicState(partition.Topic, checkpoint!.NextOffset, checkpoint.Rebuilding, checkpoint.Rebuilding && checkpoint.NextOffset > low);
            }
            positions[partition] = new TopicPartitionOffset(partition, topic.Next);
            assigned.Add((topic, high));
        }
        // Taken over only once every position is known.
        foreach (var (topic, high) in assigned)
        {
            _topics[topic.Name] = topic;
            _feed.Set(topic.Name, new OwnTopicProgress(topic.Next, high - topic.Next, topic.Rebuilding, CaughtUp: false));
            if (topic.Next == high)
                _assignedAtEnd.Add(topic);
        }
        return positions;
    }

    /// <summary>Why a topic is read anew from its start, or null to read on at the saved position.</summary>
    internal static string? ReadAnewBecause(OwnCheckpoint? checkpoint, string? topicId, long low, long high, long retainedFrom) =>
        checkpoint is null ? "no position is saved"
        : checkpoint.TopicId != topicId ? $"the topic was recreated (id {topicId ?? "none"}, saved {checkpoint.TopicId ?? "none"})"
        : checkpoint.NextOffset < low || checkpoint.NextOffset > high ? $"the saved position {checkpoint.NextOffset} is outside the partition ({low} to {high})"
        : checkpoint.NextOffset < high && checkpoint.NextOffset < retainedFrom
            ? $"unread messages from {checkpoint.NextOffset} on are older than the tombstone retention, so compaction may have removed deletes among them"
        : null;

    /// <summary>What the rebalance handlers left for after the poll.</summary>
    private async Task AfterRebalanceAsync(IConsumer<string?, byte[]?> consumer, CancellationToken ct)
    {
        if (_assignFailed is { } failed)
            throw new InvalidOperationException($"The start positions of the topics assigned could not be set ({failed.Message}).", failed);
        if (_assignedAtEnd.Count == 0)
            return;
        var atEnd = _assignedAtEnd.Where(t => _topics.GetValueOrDefault(t.Name) == t).ToList();
        _assignedAtEnd.Clear();
        foreach (var topic in atEnd)
            await AtEndAsync(consumer, topic, topic.Next, ct);
    }

    /// <summary>A position outside the partition restarts the reader, which then reads the topic anew; other errors are logged.</summary>
    private void OnConsumeError(ConsumeException ex)
    {
        if (ex.Error.Code is ErrorCode.Local_AutoOffsetReset or ErrorCode.OffsetOutOfRange or ErrorCode.Local_LogTruncation)
            throw new InvalidOperationException($"A read position is outside its partition ({ex.Error.Reason}).", ex);
        _logger.LogWarning("Reading the graph: {Reason}.", ex.Error.Reason);
    }

    /// <summary><paramref name="first"/> and what is fetched after it, without waiting; the end of a partition or an error ends the chunk.</summary>
    private static (List<ConsumeResult<string?, byte[]?>> Chunk, ConsumeResult<string?, byte[]?>? Eof, ConsumeException? Error) ReadChunk(
        IConsumer<string?, byte[]?> consumer, ConsumeResult<string?, byte[]?> first)
    {
        var chunk = new List<ConsumeResult<string?, byte[]?>> { first };
        long bytes = first.Message.Value?.Length ?? 0;
        while (chunk.Count < MaxChunk && bytes < MaxChunkBytes)
        {
            ConsumeResult<string?, byte[]?>? next;
            try
            {
                next = consumer.Consume(TimeSpan.Zero);
            }
            catch (ConsumeException ex)
            {
                return (chunk, null, ex);
            }
            if (next is null)
                break;
            if (next.IsPartitionEOF)
                return (chunk, next, null);
            chunk.Add(next);
            bytes += next.Message.Value?.Length ?? 0;
        }
        return (chunk, null, null);
    }

    /// <summary>Applies a chunk, which may span several topics, in one transaction; returns its topics.</summary>
    private async Task<List<TopicState>> ApplyAsync(IConsumer<string?, byte[]?> consumer, List<ConsumeResult<string?, byte[]?>> chunk, CancellationToken ct)
    {
        var parts = chunk.GroupBy(r => r.Topic, StringComparer.Ordinal).Select(g =>
        {
            var topic = _topics[g.Key];
            var events = g.Select(Decode).OfType<object>().ToList();
            return (Topic: topic, Chunk: new TopicChunk(topic.Name, topic.Next, g.Last().Offset.Value + 1, events));
        }).ToList();

        await using (var scope = _scopes.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<OwnGraphStore>().ApplyAsync([.. parts.Select(p => p.Chunk)], ct);
        _failures = 0;

        foreach (var (topic, part) in parts)
        {
            (topic.Next, topic.AtEnd) = (part.Next, false);
            topic.MessagesRead |= topic.Rebuilding;
            StoreForMonitoring(consumer, topic.Name, topic.Next);
            Report(consumer, topic, caughtUp: false);
        }
        return [.. parts.Select(p => p.Topic)];
    }

    /// <summary>
    /// A message as the contract says: the key is the identity, a null value is a tombstone, a type of a
    /// newer contract version is skipped quietly. A message that cannot be read is logged and skipped;
    /// it never stops the reader.
    /// </summary>
    private object? Decode(ConsumeResult<string?, byte[]?> result)
    {
        var type = result.Message.Headers?.TryGetLastBytes(GraphHeaders.Type, out var bytes) == true ? Encoding.UTF8.GetString(bytes) : null;
        try
        {
            return result.Topic == UseCaseTopics.UseCases
                ? UseCaseEventJson.Read(result.Message.Key, type, result.Message.Value)
                : GraphJson.ReadState(result.Message.Key, type, result.Message.Value);
        }
        catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException)
        {
            _logger.LogError("Skipping {TopicPartitionOffset} ({EventType}, key {Key}): {Reason}", result.TopicPartitionOffset, type, result.Message.Key, ex.Message);
            return null;
        }
    }

    /// <summary>The end of the topic if the reader has consumed up to the high watermark of the last fetch answer.</summary>
    private static long? FetchedEnd(IConsumer<string?, byte[]?> consumer, string topic)
    {
        var partition = new TopicPartition(topic, 0);
        var high = consumer.GetWatermarkOffsets(partition).High;
        var position = consumer.Position(partition);
        return !high.IsSpecial && !position.IsSpecial && position.Value == high.Value ? high.Value : null;
    }

    /// <summary>The end of the committed data: caught up once the position is saved and a rebuild has deleted the rows not on the topic.</summary>
    private async Task AtEndAsync(IConsumer<string?, byte[]?> consumer, TopicState topic, long end, CancellationToken ct)
    {
        if (topic.AtEnd && topic.Next == end)
            return;
        topic.AtEnd = true;

        await using var scope = _scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<OwnGraphStore>();
        if (topic.Next != end)
        {
            // Only commit markers and aborted messages lie between.
            await store.SavePositionAsync(topic.Name, topic.Next, end, ct);
            topic.Next = end;
        }
        if (topic.Rebuilding)
        {
            if (!await store.FinishRebuildAsync(topic.Name, topic.MessagesRead, ct))
            {
                _logger.LogWarning("{Topic} holds no message; the own graph reader keeps its rows and waits for messages.", topic.Name);
                Report(consumer, topic, caughtUp: false);
                return;
            }
            (topic.Rebuilding, topic.MessagesRead) = (false, false);
            _logger.LogInformation("Read {Topic} anew up to its end; the rows not on it are deleted.", topic.Name);
        }
        StoreForMonitoring(consumer, topic.Name, end);
        Report(consumer, topic, caughtUp: true);
    }

    private void Report(IConsumer<string?, byte[]?> consumer, TopicState topic, bool caughtUp)
    {
        var high = consumer.GetWatermarkOffsets(new TopicPartition(topic.Name, 0)).High;
        var pending = high.IsSpecial ? 0 : Math.Max(0, high.Value - topic.Next);
        _feed.Set(topic.Name, new OwnTopicProgress(topic.Next, caughtUp ? 0 : pending, topic.Rebuilding, caughtUp));
    }

    /// <summary>Stores the position; the client commits it to the group, so the lag can be monitored.</summary>
    private static void StoreForMonitoring(IConsumer<string?, byte[]?> consumer, string topic, long next)
    {
        try
        {
            consumer.StoreOffset(new TopicPartitionOffset(topic, 0, next));
        }
        catch (KafkaException)
        {
            // The database position is what counts.
        }
    }
}
