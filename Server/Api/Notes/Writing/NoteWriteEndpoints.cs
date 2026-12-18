// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Globalization;
using System.Security.Claims;
using Gaeco.Boilerplate.Api.Data;
using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;
using Gaeco.Boilerplate.Api.Writing;
using Gaeco.Graph.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Notes.Writing;

public sealed record NoteInput(string? Title, string? Text);

public sealed record ReplyInput(string? Text);

public sealed record NoteEdit(string? Title, string? Text, long BasedOn);

/// <summary>What a write sent; <see cref="Skipped"/> lists the properties left out because the user may not write them.</summary>
public sealed record WriteAccepted(string NodeId, string ChangeId, IReadOnlyList<string> Skipped);

/// <summary>Where the samples of a use case are: <c>none</c>, <c>waiting-for-rights</c>, <c>sending</c> or <c>sent</c>.</summary>
public sealed record SampleStatus(string State, IReadOnlyList<string> NotWritable, string? BatchId, bool Applied);

/// <summary>
/// Writing notes into the inbox. A user writes only what one of the user's groups may write; the app
/// sends only those properties. A write shows once the router applied it and the reader read it back.
/// </summary>
public static class NoteWriteEndpoints
{
    private const int MaxLinks = 200;

    public static void MapNoteWriteEndpoints(this RouteGroupBuilder useCase)
    {
        var write = useCase.MapGroup("").RequireAuthorization(ClientRoles.Editor);

        // A new thread on a node of any classification: the note and its isAbout in one change batch, so
        // that the router applies both or neither.
        write.MapPost("/nodes/{nodeId}/notes", async (Guid useCaseId, string nodeId, NoteInput input, ClaimsPrincipal user, IGraphReader reader,
            IGraphFeed graph, Permissions rights, RightsFeed feed, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            if (string.IsNullOrWhiteSpace(input.Text))
                return BadRequest("A note needs a text.");
            var (target, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
            if (missing is not null)
                return missing;
            if (target!.Classification == Model.Note)
                return BadRequest("A note is not written on another note: reply to it instead.");
            // The router checks only the use case; the user must also see the node the note is about.
            if (!(await rights.OfUserAsync(user, useCaseId, target.Classification, ct)).MayRead)
                return NoteAccess.Denied("read this node");

            var (values, skipped) = Writable(mine, New(user, input.Title, input.Text!));
            if (!values.ContainsKey(Model.Text))
                return NoteAccess.Denied("write the text of notes");
            var noteId = Guid.NewGuid().ToString();
            var batchId = await writer.SendChangeBatchAsync(useCaseId, null,
            [
                new NodeUpserted { UseCaseId = useCaseId, Actor = Actor(user), NodeId = noteId, Classification = Model.Note, Values = values },
                new RelationUpserted { UseCaseId = useCaseId, Actor = Actor(user), Subject = noteId, Predicate = Model.IsAbout, Object = nodeId },
            ], ct);
            return Results.Accepted($"/api/use-cases/{useCaseId}/notes/{noteId}", new WriteAccepted(noteId, batchId, skipped));
        });

        // A reply goes to the app's database, not into the graph: the graph keeps one node per thread.
        // Whoever may read the note and has the role editor may reply.
        write.MapPost("/notes/{nodeId}/replies", async (Guid useCaseId, string nodeId, ReplyInput input, ClaimsPrincipal user, IGraphReader reader,
            IGraphFeed graph, AppDb db, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (note, problem) = await ReadableNoteAsync(useCaseId, nodeId, user, reader, graph, rights, feed, http, ct);
            if (problem is not null)
                return problem;
            if (string.IsNullOrWhiteSpace(input.Text))
                return BadRequest("A reply needs a text.");
            var reply = new Reply
            {
                Id = Guid.NewGuid(),
                NoteId = note!.NodeId,
                AuthorId = NoteAccess.UserId(user)!,
                Author = NoteAccess.UserName(user),
                Text = input.Text.Trim(),
                Created = DateTimeOffset.UtcNow,
            };
            db.Replies.Add(reply);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/use-cases/{useCaseId}/notes/{nodeId}", new { reply.Id });
        });

        // Only the author edits or deletes a reply.
        write.MapPut("/notes/{nodeId}/replies/{replyId:guid}", async (Guid useCaseId, string nodeId, Guid replyId, ReplyInput input,
            ClaimsPrincipal user, IGraphReader reader, IGraphFeed graph, AppDb db, Permissions rights, RightsFeed feed, HttpContext http,
            CancellationToken ct) =>
        {
            var (reply, problem) = await OwnReplyAsync(useCaseId, nodeId, replyId, user, reader, graph, db, rights, feed, http, ct);
            if (problem is not null)
                return problem;
            if (string.IsNullOrWhiteSpace(input.Text))
                return BadRequest("A reply needs a text.");
            reply!.Text = input.Text.Trim();
            reply.Edited = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        write.MapDelete("/notes/{nodeId}/replies/{replyId:guid}", async (Guid useCaseId, string nodeId, Guid replyId, ClaimsPrincipal user,
            IGraphReader reader, IGraphFeed graph, AppDb db, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct) =>
        {
            var (reply, problem) = await OwnReplyAsync(useCaseId, nodeId, replyId, user, reader, graph, db, rights, feed, http, ct);
            if (problem is not null)
                return problem;
            db.Replies.Remove(reply!);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // An edit: only the values that change, with the version the user saw as BasedOn. If someone
        // else changed the same value since, the router keeps theirs and opens a conflict.
        write.MapPut("/notes/{nodeId}", async (Guid useCaseId, string nodeId, NoteEdit edit, ClaimsPrincipal user, Permissions rights,
            RightsFeed feed, IGraphReader reader, IGraphFeed graph, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            if (edit.Title is null && edit.Text is null)
                return BadRequest("Nothing to change.");
            if (edit.Text is not null && string.IsNullOrWhiteSpace(edit.Text))
                return BadRequest("A note needs a text.");
            var (note, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
            if (missing is not null)
                return missing;
            if (note!.Classification != Model.Note)
                return Results.NotFound();
            // Only what changes; a blank title is sent as null, the contract's "explicitly empty".
            var wanted = new Dictionary<string, string?>();
            if (edit.Title is not null)
                wanted[Model.Title] = string.IsNullOrWhiteSpace(edit.Title) ? null : edit.Title.Trim();
            if (edit.Text is not null)
                wanted[Model.Text] = edit.Text.Trim();
            var (values, skipped) = Writable(mine, wanted);
            // A note created in another app, e.g. the Instances, has no author: whoever writes it first is,
            // as far as the user may write these properties.
            if (string.IsNullOrEmpty(note.Values.GetValueOrDefault(Model.Author)))
                foreach (var (property, value) in Writable(mine, Stamp(user)).Values)
                    values[property] = value;
            if (values.Count == 0)
                return NoteAccess.Denied("write these properties of notes");
            var changeId = await writer.SendChangeAsync(new NodeUpserted
            {
                UseCaseId = useCaseId,
                Actor = Actor(user),
                NodeId = nodeId,
                Classification = Model.Note,
                Values = values,
                BasedOn = edit.BasedOn,
            }, ct);
            return Results.Accepted(value: new WriteAccepted(nodeId, changeId, skipped));
        });

        // Deleting a note ends it for everyone: the app archives the node, whoever created it (this app, a
        // user in the Instances, the samples), and deletes the replies. NodeDeleted would only withdraw
        // what the app said: the router keeps a node while another source still knows it. Its isAbout
        // shows no more once an end is archived.
        write.MapDelete("/notes/{nodeId}", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, IGraphReader reader, IGraphFeed graph,
            AppDb db, Permissions rights, RightsFeed feed, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            var (note, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
            if (missing is not null)
                return missing;
            if (note!.Classification != Model.Note)
                return Results.NotFound();

            var changeId = await writer.SendChangeAsync(new NodeUpserted
            {
                UseCaseId = useCaseId,
                Actor = Actor(user),
                NodeId = nodeId,
                Classification = Model.Note,
                Status = NodeStatus.Archived,
                BasedOn = note.Version,
            }, ct);
            await db.Replies.Where(r => r.NoteId == nodeId).ExecuteDeleteAsync(ct);
            return Results.Accepted(value: new WriteAccepted(nodeId, changeId, []));
        });

        // The samples: the app's own data, sent by the SamplePublisher once the use case may write them.
        useCase.MapGet("/samples", async (Guid useCaseId, AppDb db, Permissions access, RightsFeed feed, IGraphReader reader, CancellationToken ct) =>
            Results.Ok(await StatusAsync(useCaseId, db, access, feed, reader, ct)));

        // The samples are written on a node of the use case, as notes are: one with a name the user may read, if there is one.
        write.MapPost("/samples", async (Guid useCaseId, ClaimsPrincipal user, AppDb db, Permissions rights, RightsFeed feed, SampleSignal signal,
            IGraphReader reader, IGraphFeed graph, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            if (await db.SampleRequests.FindAsync([useCaseId], ct) is null)
            {
                if (!graph.IsCaughtUp(useCaseId))
                    return UseCaseEndpoints.NotReadYet(http, "The app is still reading the graph of this use case.");
                if (await SampleNodeAsync(useCaseId, reader, new ClassificationRights(rights, user, useCaseId), ct) is not { } node)
                    return TypedResults.Problem("The use case has no node you may read to write the samples on.", statusCode: StatusCodes.Status409Conflict);
                db.SampleRequests.Add(new SampleRequest { UseCaseId = useCaseId, RequestedBy = Actor(user), RequestedAt = DateTimeOffset.UtcNow, NodeId = node });
                await db.SaveChangesAsync(ct);
            }
            signal.Wake();
            return Results.Accepted(value: await StatusAsync(useCaseId, db, rights, feed, reader, ct));
        });

        // An empty snapshot batch withdraws everything the source "samples" said in the use case; the router
        // needs no right for that, the user needs the right to write notes like for sending them.
        write.MapDelete("/samples", async (Guid useCaseId, ClaimsPrincipal user, AppDb db, Permissions rights, RightsFeed feed,
            GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            if (await db.SampleRequests.FindAsync([useCaseId], ct) is not { } request)
                return Results.NotFound();
            var batchId = request.SentAt is null ? null : await writer.SendSnapshotAsync(useCaseId, Samples.Source, [], ct);
            var samples = Samples.NodeIds(useCaseId);
            await db.Replies.Where(r => samples.Contains(r.NoteId)).ExecuteDeleteAsync(ct);
            db.SampleRequests.Remove(request);
            await db.SaveChangesAsync(ct);
            return Results.Accepted(value: new { batchId });
        });

        // A batch is applied once the reader holds its BatchApplied; a rejected one never is (see the plugin Event Router).
        useCase.MapGet("/batches/{batchId}", async (Guid useCaseId, string batchId, IGraphReader reader, CancellationToken ct) =>
            await reader.BatchAsync(useCaseId, batchId, ct) is { } batch ? Results.Ok(batch) : Results.NotFound());
    }

    private static async Task<SampleStatus> StatusAsync(Guid useCaseId, AppDb db, Permissions access, RightsFeed feed, IGraphReader reader, CancellationToken ct)
    {
        if (await db.SampleRequests.AsNoTracking().FirstOrDefaultAsync(r => r.UseCaseId == useCaseId, ct) is not { } request)
            return new("none", [], null, false);
        if (!feed.CaughtUp)
            return new("waiting-for-rights", [], request.BatchId, false);
        var writable = await SamplePublisher.WritableAsync(access, useCaseId, ct);
        var notWritable = Model.NoteProperties.Where(p => !writable.Contains(p)).ToList();
        if (!writable.Contains(Model.Text))
            return new("waiting-for-rights", notWritable, request.BatchId, false);
        if (request.SentAt is null || request.SentProperties != SamplePublisher.Join(writable))
            return new("sending", notWritable, request.BatchId, false);
        var applied = request.BatchId is not null && await reader.BatchAsync(useCaseId, request.BatchId, ct) is not null;
        return new("sent", notWritable, request.BatchId, applied);
    }

    /// <summary>The node for the samples: of the nodes unchanged longest, the first with a readable name, else the first readable.</summary>
    private static async Task<string?> SampleNodeAsync(Guid useCaseId, IGraphReader reader, ClassificationRights others, CancellationToken ct)
    {
        string? readable = null;
        foreach (var node in await reader.NodesExceptAsync(useCaseId, Model.Note, MaxLinks, ct))
        {
            if (await others.RefAsync(node, ct) is not { } known)
                continue;
            if (known.Name is not null)
                return known.NodeId;
            readable ??= known.NodeId;
        }
        return readable;
    }

    /// <summary>The values of a new note: what the user wrote, who wrote it and when. The graph records neither.</summary>
    private static Dictionary<string, string?> New(ClaimsPrincipal user, string? title, string text)
    {
        var values = Stamp(user);
        values[Model.Text] = text.Trim();
        if (!string.IsNullOrWhiteSpace(title))
            values[Model.Title] = title.Trim();
        return values;
    }

    /// <summary>Who writes the note and when.</summary>
    private static Dictionary<string, string?> Stamp(ClaimsPrincipal user)
    {
        var values = new Dictionary<string, string?> { [Model.Created] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) };
        if (NoteAccess.UserName(user) is { } name)
            values[Model.Author] = name;
        return values;
    }

    /// <summary>
    /// The values the user may write; the others are left out and named, because a single property
    /// without Write rejects the whole node. A null value is sent: it empties the property.
    /// </summary>
    private static (Dictionary<string, string?> Values, IReadOnlyList<string> Skipped) Writable(PropertyRights rights, Dictionary<string, string?> wanted)
    {
        var values = new Dictionary<string, string?>();
        var skipped = new List<string>();
        foreach (var (property, value) in wanted)
        {
            if (rights.Writable.Contains(property))
                values[property] = value;
            else
                skipped.Add(property);
        }
        return (values, skipped);
    }

    private static IResult BadRequest(string detail) => TypedResults.Problem(detail, statusCode: StatusCodes.Status400BadRequest);

    /// <summary>The Keycloak <c>sub</c> of the user, for <c>Actor</c>: recorded by the router, not checked, and not readable by apps.</summary>
    private static string? Actor(ClaimsPrincipal user) => user.FindFirstValue("sub");

    /// <summary>The note if the user may read notes in the use case, else the answer.</summary>
    private static async Task<(GraphNode? Note, IResult? Problem)> ReadableNoteAsync(Guid useCaseId, string nodeId, ClaimsPrincipal user,
        IGraphReader reader, IGraphFeed graph, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct)
    {
        var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
        if (notReady is not null)
            return (null, notReady);
        if (!mine!.MayRead)
            return (null, NoteAccess.Denied("read notes"));
        var (note, missing) = await NoteAccess.NodeAsync(reader, graph, useCaseId, nodeId, http, ct);
        if (missing is not null)
            return (null, missing);
        return note!.Classification == Model.Note ? (note, null) : (null, Results.NotFound());
    }

    /// <summary>The reply of the note if the user wrote it, else the answer.</summary>
    private static async Task<(Reply? Reply, IResult? Problem)> OwnReplyAsync(Guid useCaseId, string nodeId, Guid replyId, ClaimsPrincipal user,
        IGraphReader reader, IGraphFeed graph, AppDb db, Permissions rights, RightsFeed feed, HttpContext http, CancellationToken ct)
    {
        var (_, problem) = await ReadableNoteAsync(useCaseId, nodeId, user, reader, graph, rights, feed, http, ct);
        if (problem is not null)
            return (null, problem);
        if (await db.Replies.FirstOrDefaultAsync(r => r.Id == replyId && r.NoteId == nodeId, ct) is not { } reply)
            return (null, Results.NotFound());
        return reply.AuthorId == NoteAccess.UserId(user)
            ? (reply, null)
            : (null, TypedResults.Problem("Only the author edits or deletes a reply.", statusCode: StatusCodes.Status403Forbidden));
    }
}
