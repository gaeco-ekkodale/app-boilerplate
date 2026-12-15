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

    /// <summary>403 with the reason, for a user whose groups lack a right on notes in the use case.</summary>
    public static IResult Denied(string what) =>
        TypedResults.Problem($"None of your groups may {what} in this use case. An admin gives the right in Access rights.",
            statusCode: StatusCodes.Status403Forbidden);

    /// <summary>The note as the user may see it: only the values of readable properties.</summary>
    public static NoteDto ToDto(GraphNode node, PropertyRights rights) => new(
        node.NodeId,
        node.Version,
        rights.Readable.Contains(Model.Title) ? node.Values.GetValueOrDefault(Model.Title) : null,
        rights.Readable.Contains(Model.Text) ? node.Values.GetValueOrDefault(Model.Text) : null);
}
