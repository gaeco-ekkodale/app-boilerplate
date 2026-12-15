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
using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;
using Gaeco.Boilerplate.Api.Writing;
using Gaeco.Graph.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Notes.Writing;

public sealed record NoteInput(string? Title, string? Text);

public sealed record NoteEdit(string? Title, string? Text, long BasedOn);

public sealed record LinkInput(string Object);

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
    public static void MapNoteWriteEndpoints(this RouteGroupBuilder useCase)
    {
        var write = useCase.MapGroup("").RequireAuthorization(ClientRoles.Editor);

        // A user's new note: one change, applied at once by the router.
        write.MapPost("/notes", async (Guid useCaseId, NoteInput input, ClaimsPrincipal user, Permissions rights, RightsFeed feed,
            GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            var (values, skipped) = Writable(mine, input.Title, input.Text);
            var nodeId = Guid.NewGuid().ToString();
            var changeId = await writer.SendChangeAsync(new NodeUpserted
            {
                UseCaseId = useCaseId,
                Actor = Actor(user),
                NodeId = nodeId,
                Classification = Model.Note,
                Values = values,
            }, ct);
            return Results.Accepted($"/api/use-cases/{useCaseId}/notes/{nodeId}", new WriteAccepted(nodeId, changeId, skipped));
        });

        // An edit: only the values that change, with the version the user saw as BasedOn. If someone
        // else changed the same value since, the router keeps theirs and opens a conflict.
        write.MapPut("/notes/{nodeId}", async (Guid useCaseId, string nodeId, NoteEdit edit, ClaimsPrincipal user, Permissions rights,
            RightsFeed feed, IGraphReader reader, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (await reader.NodeAsync(useCaseId, nodeId, ct) is not { Classification: Model.Note })
                return Results.NotFound();
            var (values, skipped) = Writable(mine!, edit.Title, edit.Text);
            if (values.Count == 0)
                return NoteAccess.Denied(skipped.Count > 0 ? "write these properties of notes" : "write notes");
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

        // Withdraws the app's statement that the note exists, and its values; the node stays while
        // another source knows it. To say "it no longer exists", archive it (Status Archived) instead.
        write.MapDelete("/notes/{nodeId}", async (Guid useCaseId, string nodeId, ClaimsPrincipal user, Permissions rights, RightsFeed feed,
            GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            var changeId = await writer.SendChangeAsync(new NodeDeleted { UseCaseId = useCaseId, Actor = Actor(user), NodeId = nodeId }, ct);
            return Results.Accepted(value: new WriteAccepted(nodeId, changeId, []));
        });

        // A link of the app: "follows" from this note to another. The app asserts it as its own source;
        // others may assert the same relation, and the app reads every relation of the graph.
        write.MapPost("/notes/{nodeId}/links", async (Guid useCaseId, string nodeId, LinkInput link, ClaimsPrincipal user, IGraphReader reader,
            Permissions rights, RightsFeed feed, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            // The ontology allows "follows" from a note to a note only: offer and send nothing else.
            if (await reader.NodeAsync(useCaseId, link.Object, ct) is not { Classification: Model.Note })
                return TypedResults.Problem("A note follows only another note of the use case.", statusCode: StatusCodes.Status400BadRequest);
            var changeId = await writer.SendChangeAsync(new RelationUpserted
            {
                UseCaseId = useCaseId,
                Actor = Actor(user),
                Subject = nodeId,
                Predicate = Model.Follows,
                Object = link.Object,
            }, ct);
            return Results.Accepted(value: new WriteAccepted(nodeId, changeId, []));
        });

        // Withdraws the app's own assertion; the relation stays while another source asserts it.
        write.MapDelete("/notes/{nodeId}/links/{objectId}", async (Guid useCaseId, string nodeId, string objectId, ClaimsPrincipal user,
            Permissions rights, RightsFeed feed, GraphWriter writer, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            var changeId = await writer.SendChangeAsync(new RelationDeleted
            {
                UseCaseId = useCaseId,
                Actor = Actor(user),
                Subject = nodeId,
                Predicate = Model.Follows,
                Object = objectId,
            }, ct);
            return Results.Accepted(value: new WriteAccepted(nodeId, changeId, []));
        });

        // The samples: the app's own data, sent by the SamplePublisher once the use case may write them.
        useCase.MapGet("/samples", async (Guid useCaseId, AppDb db, Permissions access, RightsFeed feed, IGraphReader reader, CancellationToken ct) =>
            Results.Ok(await StatusAsync(useCaseId, db, access, feed, reader, ct)));

        write.MapPost("/samples", async (Guid useCaseId, ClaimsPrincipal user, AppDb db, Permissions rights, RightsFeed feed, SampleSignal signal,
            IGraphReader reader, HttpContext http, CancellationToken ct) =>
        {
            var (mine, notReady) = await NoteAccess.OfUserAsync(rights, feed, user, useCaseId, http, ct);
            if (notReady is not null)
                return notReady;
            if (!mine!.MayWrite)
                return NoteAccess.Denied("write notes");
            if (await db.SampleRequests.FindAsync([useCaseId], ct) is null)
            {
                db.SampleRequests.Add(new SampleRequest { UseCaseId = useCaseId, RequestedBy = Actor(user), RequestedAt = DateTimeOffset.UtcNow });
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
        if (writable.Count == 0)
            return new("waiting-for-rights", notWritable, request.BatchId, false);
        if (request.SentAt is null || request.SentProperties != SamplePublisher.Join(writable))
            return new("sending", notWritable, request.BatchId, false);
        var applied = request.BatchId is not null && await reader.BatchAsync(useCaseId, request.BatchId, ct) is not null;
        return new("sent", notWritable, request.BatchId, applied);
    }

    /// <summary>The values the user may write; the others are left out and named.</summary>
    private static (Dictionary<string, string?> Values, IReadOnlyList<string> Skipped) Writable(PropertyRights rights, string? title, string? text)
    {
        var values = new Dictionary<string, string?>();
        var skipped = new List<string>();
        foreach (var (property, value) in new[] { (Model.Title, title), (Model.Text, text) })
        {
            if (value is null)
                continue;
            if (rights.Writable.Contains(property))
                values[property] = value;
            else
                skipped.Add(property);
        }
        return (values, skipped);
    }

    /// <summary>The Keycloak <c>sub</c> of the user, for <c>Actor</c>: recorded, not checked by the router.</summary>
    private static string? Actor(ClaimsPrincipal user) => user.FindFirstValue("sub");
}
