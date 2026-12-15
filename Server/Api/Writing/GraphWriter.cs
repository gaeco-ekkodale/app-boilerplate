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
using Gaeco.Graph.Contracts;

namespace Gaeco.Boilerplate.Api.Writing;

/// <summary>
/// Writes into the app's inbox <c>ekkodale.gaeco.graph.inbox.app-&lt;slug&gt;</c>, the only topic it may
/// write: each call is one Kafka transaction of a producer with a fixed <c>transactional.id</c>.
/// See 02-writing-graph-data.md.
/// </summary>
public sealed class GraphWriter : IDisposable
{
    /// <summary>How often a commit is tried after retriable errors.</summary>
    internal const int CommitAttempts = 3;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly KafkaSettings _kafka;
    private readonly KafkaConnectionLog _connection;
    private readonly ProducerConfig _config;
    private readonly Func<ProducerConfig, IProducer<string, byte[]>> _build;
    private readonly Lock _gate = new();
    private IProducer<string, byte[]>? _producer;

    public GraphWriter(KafkaSettings kafka, ILogger<GraphWriter> logger)
        : this(kafka, logger, null)
    {
    }

    /// <summary>Over the producers <paramref name="build"/> creates, by default Confluent's.</summary>
    internal GraphWriter(KafkaSettings kafka, ILogger<GraphWriter> logger, Func<ProducerConfig, IProducer<string, byte[]>>? build)
    {
        _kafka = kafka;
        _connection = new KafkaConnectionLog(logger, kafka.Id("writer"));
        _build = build ?? (config => new ProducerBuilder<string, byte[]>(config)
            .SetLogHandler(_connection.OnLog)
            .SetErrorHandler(_connection.OnError)
            .Build());
        _config = new ProducerConfig
        {
            BootstrapServers = kafka.Address,
            // Fixed: a new producer fences the old one and aborts what a crash left open.
            TransactionalId = kafka.Id("writer"),
            // The platform creates the inbox; the producer never creates a topic.
            AllowAutoCreateTopics = false,
            CompressionType = CompressionType.Zstd,
            // Bounds what librdkafka queues before the broker has it (default 1 GB).
            QueueBufferingMaxKbytes = 16 * 1024,
        };
        kafka.ApplyLogin(_config);
    }

    /// <summary>The app's inbox.</summary>
    public string Inbox => GraphTopics.Inbox(_kafka.ClientId);

    /// <summary>
    /// Sends one change without <c>BatchId</c>, e.g. a user's edit, and returns its <c>ce_id</c>: the
    /// change is handled once the node's <c>CausedBy</c> is this id (also when the router rejected it).
    /// </summary>
    public Task<string> SendChangeAsync(InboxEvent change, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid().ToString();
        // The transaction calls of the client block.
        return Task.Run(() =>
        {
            Send([ToMessage(change, id)]);
            return id;
        }, cancellationToken);
    }

    /// <summary>
    /// Sends the complete state of one source in a use case as a snapshot batch and returns its
    /// <c>BatchId</c>: what the batch leaves out, the source withdraws; an empty batch removes the source
    /// from the use case. No <c>BasedOn</c> or <c>Status</c>. The batch is applied once
    /// <see cref="Reading.IGraphReader.BatchAsync"/> finds it.
    /// </summary>
    /// <param name="useCaseId">The use case whose rights decide.</param>
    /// <param name="source">The sub-source, e.g. one import file.</param>
    /// <param name="events">Nodes, then the relations that use them.</param>
    public Task<string> SendSnapshotAsync(Guid useCaseId, string source, IReadOnlyList<InboxEvent> events, CancellationToken cancellationToken = default) =>
        SendBatchAsync(useCaseId, source, BatchMode.Snapshot, events, cancellationToken);

    /// <summary>
    /// Sends changes that belong together as one change batch and returns its <c>BatchId</c>: applied all
    /// or nothing, as single changes would apply them; nothing is withdrawn.
    /// </summary>
    /// <param name="useCaseId">The use case whose rights decide.</param>
    /// <param name="source">The sub-source, or null for the app itself.</param>
    /// <param name="events">Nodes, then the relations that use them.</param>
    public Task<string> SendChangeBatchAsync(Guid useCaseId, string? source, IReadOnlyList<InboxEvent> events, CancellationToken cancellationToken = default) =>
        SendBatchAsync(useCaseId, source, BatchMode.Changes, events, cancellationToken);

    private Task<string> SendBatchAsync(Guid useCaseId, string? source, string mode, IReadOnlyList<InboxEvent> events, CancellationToken cancellationToken)
    {
        // A new id per attempt: a batch sent again after an abort is another batch.
        var batchId = Guid.NewGuid().ToString();
        var messages = events
            .Select(e => e with { UseCaseId = useCaseId, Source = source, BatchId = batchId })
            .Append(new BatchCompleted { UseCaseId = useCaseId, Source = source, BatchId = batchId, Mode = mode })
            .Select(e => ToMessage(e, Guid.NewGuid().ToString()))
            .ToList();
        return Task.Run(() =>
        {
            Send(messages);
            return batchId;
        }, cancellationToken);
    }

    /// <summary>One inbox message: the CloudEvents headers, the key and the JSON body.</summary>
    internal Message<string, byte[]> ToMessage(InboxEvent body, string id)
    {
        var headers = new Headers();
        foreach (var (name, value) in GraphHeaders.Create(GraphEventTypes.Of(body), _kafka.ClientId, id))
            headers.Add(name, Encoding.UTF8.GetBytes(value));
        return new Message<string, byte[]>
        {
            Key = GraphKeys.ForInbox(_kafka.ClientId, body),
            Value = GraphJson.SerializeToUtf8Bytes(body),
            Headers = headers,
        };
    }

    /// <summary>Produces the messages in one transaction and returns once it is committed.</summary>
    /// <exception cref="KafkaException">Nothing was committed, or the outcome is unknown.</exception>
    private void Send(IReadOnlyList<Message<string, byte[]>> messages)
    {
        lock (_gate) // one transaction at a time per producer
        {
            var producer = Producer();
            try
            {
                producer.BeginTransaction();
                foreach (var message in messages)
                    producer.Produce(Inbox, message);
            }
            catch
            {
                Abort(producer);
                throw;
            }

            Commit(producer);
        }
    }

    private void Commit(IProducer<string, byte[]> producer)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                producer.CommitTransaction(Timeout);
                _connection.Reachable();
                return;
            }
            catch (KafkaRetriableException) when (attempt < CommitAttempts)
            {
                // The commit may be under way: ask again.
            }
            catch (KafkaTxnRequiresAbortException)
            {
                // Nothing is visible; the caller may send again (a batch with a new BatchId).
                Abort(producer);
                throw;
            }
            catch (KafkaException)
            {
                // Fatal or still failing: the outcome is unknown. The next call builds a new producer.
                Discard();
                throw;
            }
        }
    }

    /// <summary>Aborts the open transaction, so it does not hold back the inbox.</summary>
    private void Abort(IProducer<string, byte[]> producer)
    {
        try
        {
            producer.AbortTransaction(Timeout);
        }
        catch (KafkaException)
        {
            // The next producer's InitTransactions aborts it.
            Discard();
        }
    }

    /// <summary>The producer, created on first use; <c>InitTransactions</c> aborts what a crash left open.</summary>
    private IProducer<string, byte[]> Producer()
    {
        if (_producer is { } producer)
            return producer;

        producer = _build(_config);
        try
        {
            producer.InitTransactions(Timeout);
            _connection.Reachable();
        }
        catch
        {
            producer.Dispose();
            throw;
        }

        return _producer = producer;
    }

    private void Discard()
    {
        _producer?.Dispose();
        _producer = null;
    }

    public void Dispose() => _producer?.Dispose();
}
