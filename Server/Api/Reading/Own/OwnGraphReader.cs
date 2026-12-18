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
using Gaeco.Boilerplate.Api.Data;
using Gaeco.Graph.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Reading.Own;

/// <summary>The graph and the use case names from the tables of the own reader.</summary>
public sealed class OwnGraphReader(AppDb db) : IGraphReader
{
    public async Task<IReadOnlyDictionary<Guid, string>> UseCaseNamesAsync(IReadOnlyCollection<Guid> useCaseIds, CancellationToken ct) =>
        await db.OwnUseCases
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
        // A relation shows only while both ends exist and are active; the join with Active checks the
        // other end, the caller has the node itself.
        var outgoing = await (
            from relation in db.OwnRelations
            where relation.UseCaseId == useCaseId && relation.Subject == nodeId
            join node in Active(useCaseId) on relation.Object equals node.NodeId
            select new { relation.Predicate, Node = node }).Take(take).ToListAsync(ct);
        var incoming = await (
            from relation in db.OwnRelations
            where relation.UseCaseId == useCaseId && relation.Object == nodeId
            join node in Active(useCaseId) on relation.Subject equals node.NodeId
            select new { relation.Predicate, Node = node }).Take(take).ToListAsync(ct);
        return
        [
            .. outgoing.Select(l => new GraphLink(l.Predicate, true, ToNode(l.Node))),
            .. incoming.Select(l => new GraphLink(l.Predicate, false, ToNode(l.Node))),
        ];
    }

    public async Task<IReadOnlyList<GraphNode>> SubjectsAsync(Guid useCaseId, string predicate, string objectId, int take, CancellationToken ct) =>
        [.. (await (
            from relation in db.OwnRelations
            where relation.UseCaseId == useCaseId && relation.Predicate == predicate && relation.Object == objectId
            join subject in Active(useCaseId) on relation.Subject equals subject.NodeId
            join node in Active(useCaseId) on relation.Object equals node.NodeId
            select subject).Take(take).ToListAsync(ct)).Select(ToNode)];

    public async Task<IReadOnlyList<GraphRelation>> RelationsAsync(Guid useCaseId, string predicate, int take, CancellationToken ct) =>
        [.. (await (
            from relation in db.OwnRelations
            where relation.UseCaseId == useCaseId && relation.Predicate == predicate
            join subject in Active(useCaseId) on relation.Subject equals subject.NodeId
            join node in Active(useCaseId) on relation.Object equals node.NodeId
            select new { relation.Subject, Node = node }).Take(take).ToListAsync(ct)).Select(r => new GraphRelation(r.Subject, ToNode(r.Node)))];

    public async Task<AppliedBatch?> BatchAsync(Guid useCaseId, string batchId, CancellationToken ct) =>
        await db.OwnBatches.FirstOrDefaultAsync(b => b.UseCaseId == useCaseId && b.BatchId == batchId, ct) is { } batch
            ? new AppliedBatch(batch.Nodes, batch.Relations, batch.Conflicts)
            : null;

    private IQueryable<OwnNode> Active(Guid useCaseId) =>
        db.OwnNodes.Where(n => n.UseCaseId == useCaseId && n.Status == NodeStatus.Active);

    private static GraphNode ToNode(OwnNode node) => new(
        node.NodeId,
        node.Classification,
        node.Version,
        JsonSerializer.Deserialize<Dictionary<string, string?>>(node.Values) ?? [],
        node.CausedBy,
        node.UpdatedAt);
}
