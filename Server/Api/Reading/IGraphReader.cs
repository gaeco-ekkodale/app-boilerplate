// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Reading;

/// <summary>The use cases assigned to the app; <see cref="Listed"/> is false while the reader does not know them yet.</summary>
public sealed record AssignedState(bool Listed, IReadOnlyCollection<Guid> UseCases);

/// <summary>
/// An active node of a use case as the app reads it: <see cref="Values"/> maps property identifiers to a
/// string, or null for "explicitly empty"; <see cref="Version"/> is what an edit sends as <c>BasedOn</c>;
/// <see cref="CausedBy"/> is the <c>ce_id</c> of the last change handled.
/// </summary>
public sealed record GraphNode(
    string NodeId, string Classification, long Version, IReadOnlyDictionary<string, string?> Values, string CausedBy, DateTimeOffset UpdatedAt);

/// <summary>A relation of a node whose both ends are active, from whichever source asserts it.</summary>
/// <param name="Predicate">The ontology object property.</param>
/// <param name="Outgoing">True if the node is the subject, false if it is the object.</param>
/// <param name="Other">The node at the other end.</param>
public sealed record GraphLink(string Predicate, bool Outgoing, GraphNode Other);

/// <summary>A relation of one predicate whose both ends are active, with the node at its object end.</summary>
public sealed record GraphRelation(string Subject, GraphNode Object);

/// <summary>A batch the router applied, from its <c>BatchApplied</c>.</summary>
public sealed record AppliedBatch(int Nodes, int Relations, int Conflicts);

/// <summary>
/// What is being read, as one reader keeps it: the projection packages (<c>Reading/Projections</c>) or the
/// app's own consumer (<c>Reading/Own</c>). Singleton.
/// </summary>
public interface IGraphFeed
{
    /// <summary>The use cases assigned to the app in PlatformConfig: the state topics its Kafka login sees.</summary>
    AssignedState Assigned { get; }

    /// <summary>Whether the state topic of the use case is read to its end (the catch-up rule).</summary>
    bool IsCaughtUp(Guid useCaseId);

    /// <summary>Raised after <see cref="Assigned"/> or the progress of a topic changed, on the reader's thread.</summary>
    event EventHandler? Changed;
}

/// <summary>
/// The graph and the use case names as the app stored them, whichever reader wrote them. Only active
/// nodes; scoped. Callers filter by <see cref="IGraphFeed.Assigned"/>: the tables keep the rows of a use
/// case no longer assigned until it is deleted.
/// </summary>
public interface IGraphReader
{
    /// <summary>The names of the use cases that have one.</summary>
    Task<IReadOnlyDictionary<Guid, string>> UseCaseNamesAsync(IReadOnlyCollection<Guid> useCaseIds, CancellationToken ct);

    /// <summary>The active nodes of a classification, the last changed first.</summary>
    Task<IReadOnlyList<GraphNode>> NodesAsync(Guid useCaseId, string classification, int take, CancellationToken ct);

    /// <summary>The active nodes of every other classification, the longest unchanged first.</summary>
    Task<IReadOnlyList<GraphNode>> NodesExceptAsync(Guid useCaseId, string classification, int take, CancellationToken ct);

    /// <summary>The node if it is active in the use case.</summary>
    Task<GraphNode?> NodeAsync(Guid useCaseId, string nodeId, CancellationToken ct);

    /// <summary>
    /// The relations from and to the node whose ends are both active, whoever asserts them: this app, a
    /// user in another app, an importer.
    /// </summary>
    Task<IReadOnlyList<GraphLink>> LinksAsync(Guid useCaseId, string nodeId, int take, CancellationToken ct);

    /// <summary>The active nodes that point at the node by the predicate, whoever asserts the relation.</summary>
    Task<IReadOnlyList<GraphNode>> SubjectsAsync(Guid useCaseId, string predicate, string objectId, int take, CancellationToken ct);

    /// <summary>The relations of one predicate in the use case whose ends are both active, whoever asserts them.</summary>
    Task<IReadOnlyList<GraphRelation>> RelationsAsync(Guid useCaseId, string predicate, int take, CancellationToken ct);

    /// <summary>A batch once the router applied it in the use case; null until then, and for a rejected one.</summary>
    Task<AppliedBatch?> BatchAsync(Guid useCaseId, string batchId, CancellationToken ct);
}
