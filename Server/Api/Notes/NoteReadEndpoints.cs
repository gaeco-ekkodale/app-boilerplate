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

/// <summary>A note as the clients show it; <see cref="Version"/> is what an edit sends as <c>BasedOn</c>.</summary>
public sealed record NoteDto(string NodeId, long Version, string? Title, string? Text);

/// <summary>A relation of a note to another active node, whoever asserts it.</summary>
public sealed record NoteLinkDto(string Predicate, bool Outgoing, string NodeId, string Classification, string? Title);

/// <summary>The properties of a note the user may read and write in the use case.</summary>
public sealed record NoteRightsDto(IReadOnlyList<string> Readable, IReadOnlyList<string> Writable);

/// <summary>
/// Reading notes: from the graph as the app stored it (<see cref="IGraphReader"/>), only what the
/// user's groups may read. The state topic holds what the use case may read; the user may see less.
/// </summary>
public static class NoteReadEndpoints
{
    private const int MaxNotes = 500;
    private const int MaxLinks = 200;

    public static void MapNoteReadEndpoints(this RouteGroupBuilder useCase)
    {
        useCase.MapGet("/notes/rights", async (Guid useCaseId, ClaimsPrincipal user, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            return notReady ?? Results.Ok(new NoteRightsDto([.. mine!.Readable.Order()], [.. mine.Writable.Order()]));
        });

        useCase.MapGet("/notes", async (Guid useCaseId, ClaimsPrincipal user, IGraphReader reader, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            var notes = await reader.NodesAsync(useCaseId, Model.Note, MaxNotes, ct);
            return Results.Ok(notes.Select(n => NoteAccess.ToDto(n, mine)));
        });

        useCase.MapGet("/notes/{nodeId}", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, IGraphReader reader, IGraphFeed graph,
            Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            if (await reader.NodeAsync(useCaseId, nodeId, ct) is { Classification: Model.Note } note)
                return Results.Ok(NoteAccess.ToDto(note, mine));
            // Missing means absent only once the use case's topic is read to its end.
            return graph.IsCaughtUp(useCaseId)
                ? Results.NotFound()
                : UseCaseEndpoints.NotReadYet(http, "The app is still reading the graph of this use case.");
        });

        // The links of a note in the graph, also those another app or a user in the Instances wrote.
        useCase.MapGet("/notes/{nodeId}/links", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, IGraphReader reader,
            Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            var links = await reader.LinksAsync(useCaseId, nodeId, MaxLinks, ct);
            // The other end only if the user may read its classification.
            var readable = new Dictionary<string, PropertyRights> { [Model.Note] = mine };
            foreach (var classification in links.Select(l => l.Other.Classification).Distinct().Where(c => !readable.ContainsKey(c)))
                readable[classification] = await rights.OfUserAsync(user, useCaseId, classification, ct);
            return Results.Ok(links
                .Where(l => readable[l.Other.Classification].MayRead)
                .Select(l => new NoteLinkDto(l.Predicate, l.Outgoing, l.Other.NodeId, l.Other.Classification,
                    l.Other.Classification == Model.Note ? NoteAccess.ToDto(l.Other, mine).Title : null)));
        });
    }
}
