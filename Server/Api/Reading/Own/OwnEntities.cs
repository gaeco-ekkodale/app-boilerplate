// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Reading.Own;

// The tables of the app's own reader (AppDb.Own.cs). Only the reader writes them. Every row carries the
// generation of its topic's checkpoint: reading a topic anew raises it, and the rows of an older
// generation are deleted once the topic is read to its end.

/// <summary>A use case from <c>ekkodale.gaeco.core-use-case.public.usecases</c>.</summary>
public sealed class OwnUseCase
{
    public Guid UseCaseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long Generation { get; set; }
}

/// <summary>A node of a use case's state topic; <see cref="Values"/> is <c>jsonb</c>.</summary>
public sealed class OwnNode
{
    public Guid UseCaseId { get; set; }
    public string NodeId { get; set; } = string.Empty;
    public string Classification { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public long Version { get; set; }
    public string Values { get; set; } = "{}";
    public string CausedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public long Generation { get; set; }
}

/// <summary>A relation of a use case's state topic; kept while an end is missing.</summary>
public sealed class OwnRelation
{
    public Guid UseCaseId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Predicate { get; set; } = string.Empty;
    public string Object { get; set; } = string.Empty;
    public long Generation { get; set; }
}

/// <summary>A <c>BatchApplied</c> of a use case's state topic: the writer's confirmation.</summary>
public sealed class OwnBatch
{
    public Guid UseCaseId { get; set; }
    public string BatchId { get; set; } = string.Empty;
    public int Nodes { get; set; }
    public int Relations { get; set; }
    public int Conflicts { get; set; }
    public long Generation { get; set; }
}

/// <summary>The read position of one topic, saved in the same transaction as its rows.</summary>
public sealed class OwnCheckpoint
{
    public string Topic { get; set; } = string.Empty;

    /// <summary>The Kafka topic id the position belongs to; another id means the topic was recreated.</summary>
    public string? TopicId { get; set; }

    public long NextOffset { get; set; }
    public long Generation { get; set; }

    /// <summary>The topic is read anew; the rows of older generations go once it is read to its end.</summary>
    public bool Rebuilding { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
