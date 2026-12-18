// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Notes;

/// <summary>
/// A reply in the thread of a note. Replies are the app's own data in its database: the graph holds
/// only the note, so other apps see one node per thread and show the thread through the viewer.
/// </summary>
public sealed class Reply
{
    public Guid Id { get; set; }

    /// <summary>The node id of the note; a note is the same in every use case, so is its thread.</summary>
    public required string NoteId { get; set; }

    /// <summary>The Keycloak <c>sub</c> of the author: only they edit or delete the reply.</summary>
    public required string AuthorId { get; set; }

    /// <summary>The name shown, as the token gave it when the reply was written.</summary>
    public string? Author { get; set; }

    public required string Text { get; set; }

    public DateTimeOffset Created { get; set; }

    public DateTimeOffset? Edited { get; set; }
}
