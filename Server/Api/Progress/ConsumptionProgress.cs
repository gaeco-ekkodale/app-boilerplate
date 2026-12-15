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

namespace Gaeco.Boilerplate.Api.Progress;

/// <summary>Every stream the app's parts report (<see cref="IProgressSource"/>), as the hub sends it.</summary>
public sealed class ConsumptionProgress(IEnumerable<IProgressSource> sources)
{
    private readonly IProgressSource[] _sources = [.. sources];

    /// <summary>Raised after a stream changed, on the thread that changed it.</summary>
    public event EventHandler? Changed
    {
        add
        {
            foreach (var source in _sources)
                source.Changed += value;
        }
        remove
        {
            foreach (var source in _sources)
                source.Changed -= value;
        }
    }

    /// <summary>The current state of each stream.</summary>
    public IReadOnlyList<ProgressStream> Snapshot() => [.. _sources.SelectMany(s => s.Streams())];
}
