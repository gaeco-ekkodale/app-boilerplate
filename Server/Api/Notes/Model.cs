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
/// The app's model, as in <c>_docker/gaeco/</c>: the classification and properties of the guideline
/// <c>boilerplate.guideline</c>, the relations of the ontology <c>boilerplate.ttl</c>. A node's
/// <c>Classification</c> is the classification identifier, the keys of its <c>Values</c> are property
/// identifiers, a relation's <c>Predicate</c> is the full URI of an object property.
/// </summary>
public static class Model
{
    public const string Note = "https://example.org/gaeco/boilerplate#Note";
    public const string Title = "https://example.org/gaeco/boilerplate#title";
    public const string Text = "https://example.org/gaeco/boilerplate#text";

    /// <summary>The name of the user who wrote the note: the graph records no author, so the app writes it.</summary>
    public const string Author = "https://example.org/gaeco/boilerplate#author";

    /// <summary>When the note was written, ISO 8601 in UTC; the graph records no time of its own either.</summary>
    public const string Created = "https://example.org/gaeco/boilerplate#created";

    /// <summary>The node a note is written on: domain <see cref="Note"/>, range any class (<c>owl:Thing</c>).</summary>
    public const string IsAbout = "https://example.org/gaeco/boilerplate#isAbout";

    /// <summary>The properties of a note.</summary>
    public static IReadOnlyList<string> NoteProperties { get; } = [Title, Text, Author, Created];
}
