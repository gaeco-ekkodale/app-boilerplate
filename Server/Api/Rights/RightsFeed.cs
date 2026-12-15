// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Access.Projection;

namespace Gaeco.Boilerplate.Api.Rights;

/// <summary>
/// Whether the access projection is read to its end, and a signal once changed rights are read to the
/// end. A writer that waits for rights wakes on <see cref="RightsChanged"/> instead of asking on a timer.
/// </summary>
public sealed class RightsFeed : IProgressSource
{
    private readonly IAccessProjectionProgress _progress;

    // The first catch-up after the start counts as a change.
    private int _changed = 1;

    public RightsFeed(IAccessProjectionProgress progress)
    {
        _progress = progress;
        _progress.Changed += OnProgressChanged;
    }

    /// <summary>Whether every rights topic is read to its end; until then a missing right is not absent.</summary>
    public bool CaughtUp => _progress.Current.CaughtUp;

    /// <summary>Raised once the projection is caught up after rights changed, on the reader's thread.</summary>
    public event EventHandler? RightsChanged;

    public event EventHandler? Changed
    {
        add => _progress.Changed += value;
        remove => _progress.Changed -= value;
    }

    public IEnumerable<ProgressStream> Streams()
    {
        var current = _progress.Current;
        return [new("rights", current.Pending, current.Topics.Values.Sum(t => t.Position), null, current.LastError is not null, current.Rebuilding)];
    }

    /// <summary>A batch changed rights; <see cref="RightsChanged"/> follows once the projection is caught up.</summary>
    internal void MarkChanged() => Interlocked.Exchange(ref _changed, 1);

    private void OnProgressChanged(object? sender, EventArgs e)
    {
        // CaughtUp turns true only after the last batch is saved, so the rights are readable now.
        if (_progress.Current.CaughtUp && Interlocked.Exchange(ref _changed, 0) == 1)
            RightsChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Marks changed rights in <see cref="RightsFeed"/>; runs inside the projection's transaction, so it only marks.</summary>
public sealed class RightsChangedHandler(RightsFeed feed) : IAccessProjectionHandler
{
    public Task OnBatchAppliedAsync(AccessChanges changes, CancellationToken cancellationToken)
    {
        if (changes.UpsertedClassificationRights.Count > 0 || changes.DeletedClassificationRights.Count > 0
            || changes.UpsertedUserGroups.Count > 0 || changes.DeletedUserGroups.Count > 0)
            feed.MarkChanged();
        return Task.CompletedTask;
    }
}
