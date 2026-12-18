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
using Gaeco.Boilerplate.Api.Data;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Notes;

public sealed record NoteDto(string NodeId, long Version, string? Title, string? Text, string? Author, string? Created);

/// <summary>A reply; <c>Mine</c> if the user wrote it and may edit or delete it.</summary>
public sealed record ReplyDto(Guid Id, string? Author, string Text, DateTimeOffset Created, DateTimeOffset? Edited, bool Mine);

public sealed record NodeRefDto(string NodeId, string Classification, string? Name);

public sealed record ThreadDto(NoteDto Note, NodeRefDto? About, IReadOnlyList<ReplyDto> Replies);

public sealed record ThreadSummaryDto(NoteDto Note, NodeRefDto? About, int Replies, DateTimeOffset LastActivity);

public sealed record NodeNotesDto(NodeRefDto Node, IReadOnlyList<ThreadDto> Threads);

public sealed record NoteRightsDto(IReadOnlyList<string> Readable, IReadOnlyList<string> Writable);

/// <summary>
/// The reads of the app: the notes come from the graph, their replies from the app's database. Whoever
/// may read notes in the use case reads their replies.
/// </summary>
public static class NoteReadEndpoints
{
    private const int MaxNotes = 500;
    private const int MaxRelations = 5000;
    private const int MaxLinks = 200;
    private const int MaxThreads = 50;

    public static void MapNoteReadEndpoints(this RouteGroupBuilder useCase)
    {
        useCase.MapGet("/notes/rights", async (Guid useCaseId, ClaimsPrincipal user, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            return notReady ?? Results.Ok(new NoteRightsDto([.. mine!.Readable.Order()], [.. mine.Writable.Order()]));
        });

        // The overview: every thread of the use case, the last active first.
        useCase.MapGet("/notes", async (Guid useCaseId, ClaimsPrincipal user, IGraphReader reader, AppDb db, Permissions rights, RightsFeed feed,
            HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            var notes = await reader.NodesAsync(useCaseId, Model.Note, MaxNotes, ct);
            var ids = notes.Select(n => n.NodeId).ToList();
            var replies = await db.Replies.AsNoTracking()
                .Where(r => ids.Contains(r.NoteId))
                .GroupBy(r => r.NoteId)
                .Select(g => new { NoteId = g.Key, Count = g.Count(), Last = g.Max(r => r.Edited ?? r.Created) })
                .ToDictionaryAsync(r => r.NoteId, ct);
            var about = (await reader.RelationsAsync(useCaseId, Model.IsAbout, MaxRelations, ct))
                .DistinctBy(r => r.Subject)
                .ToDictionary(r => r.Subject, r => r.Object);
            var others = new ClassificationRights(rights, user, useCaseId);
            var threads = new List<ThreadSummaryDto>();
            foreach (var note in notes)
            {
                var target = about.TryGetValue(note.NodeId, out var node) ? await others.RefAsync(node, ct) : null;
                var answers = replies.GetValueOrDefault(note.NodeId);
                var last = answers is not null && answers.Last > note.UpdatedAt ? answers.Last : note.UpdatedAt;
                threads.Add(new ThreadSummaryDto(NoteAccess.ToDto(note, mine), target, answers?.Count ?? 0, last));
            }
            return Results.Ok(threads.OrderByDescending(t => t.LastActivity));
        });

        // A thread: the note and its replies.
        useCase.MapGet("/notes/{nodeId}", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, IGraphReader reader, IGraphFeed graph,
            AppDb db, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            var (node, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
            if (missing is not null)
                return missing;
            if (node!.Classification != Model.Note)
                return Results.NotFound();
            var replies = await RepliesAsync(db, user, [nodeId], ct);
            var others = new ClassificationRights(rights, user, useCaseId);
            var about = (await reader.LinksAsync(useCaseId, nodeId, MaxLinks, ct)).FirstOrDefault(l => l.Outgoing && l.Predicate == Model.IsAbout) is { } link
                ? await others.RefAsync(link.Other, ct)
                : null;
            return Results.Ok(Thread(node, about, mine, replies));
        });

        // The threads written on a node of any classification: what the viewer shows next to a selection.
        useCase.MapGet("/nodes/{nodeId}/notes", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, IGraphReader reader, IGraphFeed graph,
            AppDb db, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayRead)
                return NoteAccess.Denied("read notes");
            var (node, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
            if (missing is not null)
                return missing;
            var others = new ClassificationRights(rights, user, useCaseId);
            if (await others.RefAsync(node!, ct) is not { } target)
                return NoteAccess.Denied("read this node");
            var notes = await reader.SubjectsAsync(useCaseId, Model.IsAbout, nodeId, MaxThreads, ct);
            var replies = await RepliesAsync(db, user, [.. notes.Select(n => n.NodeId)], ct);
            var threads = notes.Select(note => Thread(note, target, mine, replies)).OrderByDescending(t => t.Note.Created, StringComparer.Ordinal);
            return Results.Ok(new NodeNotesDto(target, [.. threads]));
        });
    }

    /// <summary>The replies of the notes from the app's database, the oldest first.</summary>
    private static async Task<ILookup<string, ReplyDto>> RepliesAsync(AppDb db, ClaimsPrincipal user, IReadOnlyCollection<string> noteIds, CancellationToken ct)
    {
        var me = NoteAccess.UserId(user);
        var replies = await db.Replies.AsNoTracking()
            .Where(r => noteIds.Contains(r.NoteId))
            .OrderBy(r => r.Created)
            .ToListAsync(ct);
        return replies.ToLookup(r => r.NoteId, r => new ReplyDto(r.Id, r.Author, r.Text, r.Created, r.Edited, r.AuthorId == me));
    }

    private static ThreadDto Thread(GraphNode note, NodeRefDto? about, PropertyRights notes, ILookup<string, ReplyDto> replies) =>
        new(NoteAccess.ToDto(note, notes), about, [.. replies[note.NodeId]]);
}
