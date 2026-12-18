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
using System.Security.Cryptography;
using System.Text;
using Gaeco.Graph.Contracts;

namespace Gaeco.Boilerplate.Api.Notes.Writing;

/// <summary>The app's own source data of the example: two notes on the node chosen when they were asked for.</summary>
public static class Samples
{
    /// <summary>The <c>Source</c> of the samples; the router keeps them as <c>app-boilerplate/samples</c>.</summary>
    public const string Source = "samples";

    private const string Author = "Boilerplate samples";

    private static readonly (string Name, string? Title, string Text)[] Notes =
    [
        ("sample-1", "Welcome to the notes",
            "Notes hang on any node of the graph, like this one. Select a building, a room or a document in another app and write one in the viewer bar, tab Notes."),
        ("sample-2", "Replies stay in the app",
            "The graph holds one node per note. Its replies are the app's own data in its database; other apps show them through the viewer. Reply here to try it."),
    ];

    /// <summary>
    /// The complete state of the source with only the <paramref name="writable"/> properties: the router
    /// rejects a whole batch if the use case may not write one property of it. The notes come before
    /// their isAbout to <paramref name="about"/>.
    /// </summary>
    /// <param name="requestedAt">When the samples were asked for: their <c>created</c>, the same each time they are sent.</param>
    public static IReadOnlyList<InboxEvent> Snapshot(Guid useCaseId, IReadOnlySet<string> writable, DateTimeOffset requestedAt, string about)
    {
        var events = new List<InboxEvent>();
        for (var i = 0; i < Notes.Length; i++)
        {
            var (name, title, text) = Notes[i];
            events.Add(new NodeUpserted
            {
                UseCaseId = useCaseId,
                NodeId = NodeId(useCaseId, name),
                Classification = Model.Note,
                Values = new Dictionary<string, string?>
                {
                    [Model.Title] = title,
                    [Model.Text] = text,
                    [Model.Author] = Author,
                    [Model.Created] = requestedAt.AddSeconds(i).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                }.Where(v => v.Value is not null && writable.Contains(v.Key)).ToDictionary(),
            });
        }
        events.AddRange(Notes.Select(note => new RelationUpserted
        {
            UseCaseId = useCaseId,
            Subject = NodeId(useCaseId, note.Name),
            Predicate = Model.IsAbout,
            Object = about,
        }));
        return events;
    }

    /// <summary>The notes of the samples in the use case.</summary>
    public static IReadOnlyList<string> NodeIds(Guid useCaseId) => [.. Notes.Select(n => NodeId(useCaseId, n.Name))];

    /// <summary>
    /// A node id derived from the use case and the name, so that sending again names the same nodes. The
    /// graph is one for all use cases: the use case is part of the id, so each gets samples of its own.
    /// </summary>
    public static string NodeId(Guid useCaseId, string name) =>
        new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{useCaseId:D}/{name}"))[..16]).ToString("D");
}
