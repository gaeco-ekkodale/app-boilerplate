// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Notes.Writing;

/// <summary>
/// A use case asked for the sample notes: the app's own data, which it sends as a snapshot batch once
/// the use case may write them. A row of the app's own table <c>sample_request</c>.
/// </summary>
public sealed class SampleRequest
{
    public Guid UseCaseId { get; set; }

    /// <summary>The Keycloak <c>sub</c> of the user who asked.</summary>
    public string? RequestedBy { get; set; }

    public DateTimeOffset RequestedAt { get; set; }

    /// <summary>The node the samples are written on, chosen when they were asked for.</summary>
    public required string NodeId { get; set; }

    /// <summary>The properties sent last, sorted and comma-separated; null until something was sent.</summary>
    public string? SentProperties { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    /// <summary>The batch sent last; applied once the graph holds its <c>BatchApplied</c>.</summary>
    public string? BatchId { get; set; }
}
