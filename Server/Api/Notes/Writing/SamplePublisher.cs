// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Threading.Channels;
using Gaeco.Boilerplate.Api.Data;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;
using Gaeco.Boilerplate.Api.Writing;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Notes.Writing;

/// <summary>Wakes the <see cref="SamplePublisher"/>; one pending wake-up is enough, it looks at everything.</summary>
public sealed class SampleSignal
{
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public void Wake() => _wake.Writer.TryWrite(true);

    internal ValueTask<bool> WaitAsync(CancellationToken ct) => _wake.Reader.ReadAsync(ct);
}

/// <summary>
/// Sends the samples of every <see cref="SampleRequest"/> once its use case is assigned and may write
/// notes, with only the properties it may write, and again when that set changes. It runs when
/// something changed (a request, the assigned use cases, the rights), never on a timer; only after a
/// failed send it tries again after a delay.
/// </summary>
public sealed class SamplePublisher(
    SampleSignal signal,
    IGraphFeed graph,
    RightsFeed rights,
    IServiceScopeFactory scopes,
    ILogger<SamplePublisher> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LastRetry = TimeSpan.FromMinutes(5);

    private AssignedState _seen = new(false, []);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        graph.Changed += OnGraphChanged;
        rights.RightsChanged += OnRightsChanged;
        var retry = FirstRetry;
        try
        {
            signal.Wake();
            while (true)
            {
                await signal.WaitAsync(stoppingToken);
                // Decide only on complete data: the use cases listed, the rights read to their end.
                // Both raise their event again once they are.
                if (!graph.Assigned.Listed || !rights.CaughtUp)
                    continue;
                try
                {
                    await PublishAsync(stoppingToken);
                    retry = FirstRetry;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Sending the samples failed; trying again in {Delay} s.", retry.TotalSeconds);
                    _ = WakeAfterAsync(retry, stoppingToken);
                    retry = TimeSpan.FromTicks(Math.Min(LastRetry.Ticks, retry.Ticks * 2));
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown.
        }
        finally
        {
            graph.Changed -= OnGraphChanged;
            rights.RightsChanged -= OnRightsChanged;
        }
    }

    /// <summary>
    /// The graph reports every progress; only the assigned use cases matter here: once they are listed,
    /// and whenever the set changes after that.
    /// </summary>
    private void OnGraphChanged(object? sender, EventArgs e)
    {
        var current = graph.Assigned;
        var previous = Interlocked.Exchange(ref _seen, current);
        if (current.Listed && (!previous.Listed || current.UseCases.Count != previous.UseCases.Count || current.UseCases.Except(previous.UseCases).Any()))
            signal.Wake();
    }

    private void OnRightsChanged(object? sender, EventArgs e) => signal.Wake();

    private async Task WakeAfterAsync(TimeSpan delay, CancellationToken ct)
    {
        try
        {
            await Task.Delay(delay, ct);
            signal.Wake();
        }
        catch (OperationCanceledException)
        {
            // Shutdown.
        }
    }

    private async Task PublishAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var access = scope.ServiceProvider.GetRequiredService<Permissions>();
        var writer = scope.ServiceProvider.GetRequiredService<GraphWriter>();
        var assigned = graph.Assigned.UseCases;

        foreach (var request in await db.SampleRequests.ToListAsync(ct))
        {
            // Pending until an admin assigns the use case to the app.
            if (!assigned.Contains(request.UseCaseId))
                continue;
            var writable = await WritableAsync(access, request.UseCaseId, ct);
            // Pending until the use case may write the text of notes.
            if (!writable.Contains(Model.Text))
                continue;
            var properties = Join(writable);
            if (request.SentAt is not null && request.SentProperties == properties)
                continue;

            request.BatchId = await writer.SendSnapshotAsync(request.UseCaseId, Samples.Source, Samples.Snapshot(request.UseCaseId, writable, request.RequestedAt, request.NodeId), ct);
            (request.SentProperties, request.SentAt) = (properties, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Sent the samples to use case {UseCase} with {Properties}.", request.UseCaseId, properties);
        }
    }

    /// <summary>The note properties the use case may write: all its user groups together, as the router checks.</summary>
    internal static async Task<IReadOnlySet<string>> WritableAsync(Permissions access, Guid useCaseId, CancellationToken ct)
    {
        var rights = await access.OfUseCaseAsync(useCaseId, Model.Note, ct);
        return Model.NoteProperties.Where(rights.Writable.Contains).ToHashSet(StringComparer.Ordinal);
    }

    internal static string Join(IEnumerable<string> properties) => string.Join(",", properties.Order(StringComparer.Ordinal));
}
