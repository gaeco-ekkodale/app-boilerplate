// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Security.Claims;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;

namespace Gaeco.Boilerplate.Api.Notes;

/// <summary>
/// The user's rights on notes in a use case, or the answer while the rights are still being read: a
/// missing right counts as absent only once the access projection is caught up.
/// </summary>
internal static class NoteAccess
{
    public static async Task<(PropertyRights? Rights, IResult? NotReady)> OfUserAsync(
        Permissions rights, RightsFeed feed, ClaimsPrincipal user, Guid useCaseId, HttpContext http, CancellationToken ct) =>
        feed.CaughtUp
            ? (await rights.OfUserAsync(user, useCaseId, Model.Note, ct), null)
            : (null, UseCaseEndpoints.NotReadYet(http, "The app is still reading the access rights."));

    /// <summary>403 with the reason, for a user whose groups lack a right in the use case.</summary>
    public static IResult Denied(string what) =>
        TypedResults.Problem($"None of your groups may {what} in this use case. An admin gives the right in Access rights.",
            statusCode: StatusCodes.Status403Forbidden);

    /// <summary>
    /// The node if it is active in the use case, else the answer: 404 once the use case's topic is read to
    /// its end, 503 before, because a missing node is absent only then.
    /// </summary>
    public static async Task<(GraphNode? Node, IResult? Missing)> NodeAsync(
        IGraphReader reader, IGraphFeed graph, Guid useCaseId, string nodeId, HttpContext http, CancellationToken ct)
    {
        if (await reader.NodeAsync(useCaseId, nodeId, ct) is { } node)
            return (node, null);
        return (null, graph.IsCaughtUp(useCaseId)
            ? Results.NotFound()
            : UseCaseEndpoints.NotReadYet(http, "The app is still reading the graph of this use case."));
    }

    /// <summary>The Keycloak <c>sub</c> of the user.</summary>
    public static string? UserId(ClaimsPrincipal user) => user.FindFirstValue("sub");

    /// <summary>The name a note or reply shows: the token's <c>name</c>, else the user name.</summary>
    public static string? UserName(ClaimsPrincipal user) => user.FindFirstValue("name") ?? user.FindFirstValue("preferred_username");

    /// <summary>The note as the user may see it: only the values of readable properties.</summary>
    public static NoteDto ToDto(GraphNode node, PropertyRights rights)
    {
        string? Value(string property) => rights.Readable.Contains(property) ? node.Values.GetValueOrDefault(property) : null;
        return new(node.NodeId, node.Version, Value(Model.Title), Value(Model.Text), Value(Model.Author), Value(Model.Created));
    }
}

/// <summary>
/// The user's rights per classification within one request: a note links to nodes of any classification,
/// and the user sees such a node only if a group may read its classification.
/// </summary>
internal sealed class ClassificationRights(Permissions rights, ClaimsPrincipal user, Guid useCaseId)
{
    private readonly Dictionary<string, PropertyRights> _known = new(StringComparer.Ordinal);

    public async Task<PropertyRights> OfAsync(string classification, CancellationToken ct)
    {
        if (!_known.TryGetValue(classification, out var known))
            _known[classification] = known = await rights.OfUserAsync(user, useCaseId, classification, ct);
        return known;
    }

    /// <summary>The node as a reference with its name, or null if the user may not read its classification.</summary>
    public async Task<NodeRefDto?> RefAsync(GraphNode node, CancellationToken ct) =>
        await OfAsync(node.Classification, ct) is { MayRead: true } readable
            ? new NodeRefDto(node.NodeId, node.Classification, NodeNames.Of(node, readable))
            : null;
}
