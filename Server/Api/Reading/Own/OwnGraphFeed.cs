// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Collections.Concurrent;
using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Graph.Contracts;
using Gaeco.UseCase.Contracts;

namespace Gaeco.Boilerplate.Api.Reading.Own;

/// <summary>The progress of one topic the own reader reads.</summary>
internal sealed record OwnTopicProgress(long Position, long Pending, bool Rebuilding, bool CaughtUp);

/// <summary>
/// What the own reader reads now: its state topics are the assigned use cases, as the broker shows the
/// app's login only the topics it may read. Updated by <see cref="OwnGraphConsumer"/>.
/// </summary>
public sealed class OwnGraphFeed : IGraphFeed, IProgressSource
{
    private readonly ConcurrentDictionary<string, OwnTopicProgress> _topics = new(StringComparer.Ordinal);
    private volatile bool _listed;
    private volatile bool _retrying;

    public AssignedState Assigned => new(
        _listed,
        [.. _topics.Keys.Select(t => GraphTopics.TryParseCurrent(t, out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty)]);

    public bool IsCaughtUp(Guid useCaseId) =>
        _topics.TryGetValue(GraphTopics.Current(useCaseId), out var topic) && topic.CaughtUp;

    public event EventHandler? Changed;

    public IEnumerable<ProgressStream> Streams()
    {
        var useCases = _topics.GetValueOrDefault(UseCaseTopics.UseCases);
        var graph = _topics.Where(t => t.Key != UseCaseTopics.UseCases).Select(t => t.Value).ToList();
        return
        [
            new("useCases", useCases?.Pending ?? 0, useCases?.Position ?? 0, null, _retrying, useCases?.Rebuilding ?? false),
            new("graph", graph.Sum(t => t.Pending), graph.Sum(t => t.Position), null, _retrying, graph.Any(t => t.Rebuilding)),
        ];
    }

    /// <summary>The group has assigned the reader its topics, or there are none to assign.</summary>
    internal void SetListed()
    {
        if (_listed)
            return;
        _listed = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void Set(string topic, OwnTopicProgress progress)
    {
        _topics[topic] = progress;
        _retrying = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The reader no longer reads the topic: its use case is no longer assigned, its rows stay hidden.</summary>
    internal void Remove(string topic)
    {
        if (_topics.TryRemove(topic, out _))
            Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>After a restart, the first assignment: a topic not assigned again is not read any more.</summary>
    internal void RetainOnly(IReadOnlyCollection<string> topics)
    {
        foreach (var topic in _topics.Keys.Where(t => !topics.Contains(t)))
            _topics.TryRemove(topic, out _);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The reader restarts after an error: nothing is caught up until it reads again.</summary>
    internal void Restarting()
    {
        _retrying = true;
        foreach (var (topic, progress) in _topics)
            _topics[topic] = progress with { CaughtUp = false };
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
