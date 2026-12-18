// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Text.Json;
using Gaeco.Graph.Contracts;
using Gaeco.Graph.Projection;
using Gaeco.Graph.Projection.Entities;
using Gaeco.UseCase.Projection;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Reading.Projections;

/// <summary>The graph from the tables of <c>Gaeco.Graph.Projection</c>, the names from <c>Gaeco.UseCase.Projection</c>.</summary>
public sealed class ProjectionGraphReader(IGraphQueries graph, IUseCaseQueries useCases) : IGraphReader
{
    public async Task<IReadOnlyDictionary<Guid, string>> UseCaseNamesAsync(IReadOnlyCollection<Guid> useCaseIds, CancellationToken ct) =>
        await useCases.UseCases
            .Where(u => useCaseIds.Contains(u.UseCaseId))
            .ToDictionaryAsync(u => u.UseCaseId, u => u.Name, ct);

    public async Task<IReadOnlyList<GraphNode>> NodesAsync(Guid useCaseId, string classification, int take, CancellationToken ct) =>
        [.. (await Active(useCaseId)
            .Where(n => n.Classification == classification)
            .OrderByDescending(n => n.UpdatedAt)
            .Take(take)
            .ToListAsync(ct)).Select(ToNode)];

    public async Task<IReadOnlyList<GraphNode>> NodesExceptAsync(Guid useCaseId, string classification, int take, CancellationToken ct) =>
        [.. (await Active(useCaseId)
            .Where(n => n.Classification != classification)
            .OrderBy(n => n.UpdatedAt)
            .Take(take)
            .ToListAsync(ct)).Select(ToNode)];

    public async Task<GraphNode?> NodeAsync(Guid useCaseId, string nodeId, CancellationToken ct) =>
        await Active(useCaseId).FirstOrDefaultAsync(n => n.NodeId == nodeId, ct) is { } node ? ToNode(node) : null;

    public async Task<IReadOnlyList<GraphLink>> LinksAsync(Guid useCaseId, string nodeId, int take, CancellationToken ct)
    {
        // VisibleRelations: both ends exist in the use case and are active.
        var outgoing = await (
            from relation in graph.VisibleRelations
            where relation.UseCaseId == useCaseId && relation.Subject == nodeId
            join node in graph.Nodes on new { relation.UseCaseId, NodeId = relation.Object } equals new { node.UseCaseId, node.NodeId }
            select new { relation.Predicate, Node = node }).Take(take).ToListAsync(ct);
        var incoming = await (
            from relation in graph.VisibleRelations
            where relation.UseCaseId == useCaseId && relation.Object == nodeId
            join node in graph.Nodes on new { relation.UseCaseId, NodeId = relation.Subject } equals new { node.UseCaseId, node.NodeId }
            select new { relation.Predicate, Node = node }).Take(take).ToListAsync(ct);
        return
        [
            .. outgoing.Select(l => new GraphLink(l.Predicate, true, ToNode(l.Node))),
            .. incoming.Select(l => new GraphLink(l.Predicate, false, ToNode(l.Node))),
        ];
    }

    public async Task<IReadOnlyList<GraphNode>> SubjectsAsync(Guid useCaseId, string predicate, string objectId, int take, CancellationToken ct) =>
        [.. (await (
            from relation in graph.VisibleRelations
            where relation.UseCaseId == useCaseId && relation.Predicate == predicate && relation.Object == objectId
            join node in graph.Nodes on new { relation.UseCaseId, NodeId = relation.Subject } equals new { node.UseCaseId, node.NodeId }
            select node).Take(take).ToListAsync(ct)).Select(ToNode)];

    public async Task<IReadOnlyList<GraphRelation>> RelationsAsync(Guid useCaseId, string predicate, int take, CancellationToken ct) =>
        [.. (await (
            from relation in graph.VisibleRelations
            where relation.UseCaseId == useCaseId && relation.Predicate == predicate
            join node in graph.Nodes on new { relation.UseCaseId, NodeId = relation.Object } equals new { node.UseCaseId, node.NodeId }
            select new { relation.Subject, Node = node }).Take(take).ToListAsync(ct)).Select(r => new GraphRelation(r.Subject, ToNode(r.Node)))];

    public async Task<AppliedBatch?> BatchAsync(Guid useCaseId, string batchId, CancellationToken ct) =>
        await graph.Batches.FirstOrDefaultAsync(b => b.UseCaseId == useCaseId && b.BatchId == batchId, ct) is { } batch
            ? new AppliedBatch(batch.Nodes, batch.Relations, batch.Conflicts)
            : null;

    private IQueryable<ProjectedNode> Active(Guid useCaseId) =>
        graph.Nodes.Where(n => n.UseCaseId == useCaseId && n.Status == NodeStatus.Active);

    private static GraphNode ToNode(ProjectedNode node) => new(
        node.NodeId,
        node.Classification,
        node.Version,
        JsonSerializer.Deserialize<Dictionary<string, string?>>(node.Values) ?? [],
        node.CausedBy,
        node.UpdatedAt);
}
