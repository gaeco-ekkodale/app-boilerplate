// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Security.Cryptography;
using System.Text;
using Gaeco.Graph.Contracts;

namespace Gaeco.Boilerplate.Api.Notes.Writing;

/// <summary>The app's own source data of the example: three notes, each following the one before.</summary>
public static class Samples
{
    /// <summary>The <c>Source</c> of the samples; the router keeps them as <c>app-boilerplate/samples</c>.</summary>
    public const string Source = "samples";

    private static readonly (string Name, string Title, string Text)[] Notes =
    [
        ("sample-1", "Welcome", "Sent as one snapshot batch, with the properties the use case may write."),
        ("sample-2", "Edit me", "An edit is a single change with BasedOn."),
        ("sample-3", "Viewer", "Select a note to open the viewer next to the app."),
    ];

    /// <summary>
    /// The complete state of the source with only the <paramref name="writable"/> properties: the router
    /// rejects a whole batch if the use case may not write one property of it. Nodes before the
    /// relations that use them.
    /// </summary>
    public static IReadOnlyList<InboxEvent> Snapshot(Guid useCaseId, IReadOnlySet<string> writable)
    {
        var events = new List<InboxEvent>();
        foreach (var (name, title, text) in Notes)
        {
            var values = new Dictionary<string, string?> { [Model.Title] = title, [Model.Text] = text }
                .Where(v => writable.Contains(v.Key))
                .ToDictionary();
            events.Add(new NodeUpserted { UseCaseId = useCaseId, NodeId = NodeId(useCaseId, name), Classification = Model.Note, Values = values });
        }
        for (var i = 1; i < Notes.Length; i++)
        {
            events.Add(new RelationUpserted
            {
                UseCaseId = useCaseId,
                Subject = NodeId(useCaseId, Notes[i].Name),
                Predicate = Model.Follows,
                Object = NodeId(useCaseId, Notes[i - 1].Name),
            });
        }
        return events;
    }

    /// <summary>
    /// A node id derived from the use case and the name, so that sending again names the same nodes. The
    /// graph is one for all use cases: the use case is part of the id, so each gets samples of its own.
    /// </summary>
    public static string NodeId(Guid useCaseId, string name) =>
        new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{useCaseId:D}/{name}"))[..16]).ToString("D");
}
