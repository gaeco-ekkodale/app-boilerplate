// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Platform;

/// <summary>
/// One stream of the progress hub: <c>pending</c> is end offset minus saved position (0 when caught
/// up), <c>applied</c> the saved position, <c>rereading</c> true while the topic is read again from its
/// start, <c>retrying</c> true while the reader restarts after an error.
/// </summary>
public sealed record ProgressStream(string Source, long Pending, long Applied, string? SubjectId, bool Retrying, bool Rereading);

/// <summary>
/// Something the app reads or sends and reports on the progress hub. Each part registers its own
/// sources, so the hub needs no change when a part is removed.
/// </summary>
public interface IProgressSource
{
    /// <summary>The current state of the source's streams.</summary>
    IEnumerable<ProgressStream> Streams();

    /// <summary>Raised after a stream changed, on the thread that changed it.</summary>
    event EventHandler? Changed;
}
