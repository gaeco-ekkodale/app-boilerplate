// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;

namespace Gaeco.Boilerplate.Api.Notes;

/// <summary>
/// A name to show for a node of any classification. The guideline does not mark which property names
/// a classification, so this takes a readable property whose identifier ends in <c>name</c>
/// (<c>…/Building/Name</c>, <c>…#name</c>), as the Instance Service does; a note shows its title.
/// </summary>
internal static class NodeNames
{
    private const int ExcerptLength = 60;

    public static string? Of(GraphNode node, PropertyRights rights)
    {
        string? Readable(string property) =>
            rights.Readable.Contains(property) && node.Values.GetValueOrDefault(property) is { } value && !string.IsNullOrWhiteSpace(value)
                ? value
                : null;

        if (node.Classification == Model.Note)
            return Readable(Model.Title) ?? Excerpt(Readable(Model.Text));
        return node.Values.Keys
            .Where(IsName)
            .Order(StringComparer.Ordinal)
            .Select(Readable)
            .FirstOrDefault(v => v is not null);
    }

    /// <summary>Whether the last segment of a property identifier is <c>name</c>, in any case.</summary>
    internal static bool IsName(string identifier) =>
        identifier[(identifier.LastIndexOfAny(['/', '#']) + 1)..].Equals("name", StringComparison.OrdinalIgnoreCase);

    private static string? Excerpt(string? text) =>
        text is null ? null : text.Length <= ExcerptLength ? text : $"{text[..ExcerptLength].TrimEnd()}…";
}
