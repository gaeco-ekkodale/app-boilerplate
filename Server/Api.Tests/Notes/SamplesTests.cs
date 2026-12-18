// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Notes;
using Gaeco.Boilerplate.Api.Notes.Writing;
using Gaeco.Graph.Contracts;

namespace Gaeco.Boilerplate.Api.Tests.Notes;

public class SamplesTests
{
    private static readonly Guid UseCase = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset RequestedAt = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);
    private const string About = "building-1";

    [Fact]
    public void Sends_only_the_writable_properties()
    {
        var events = Samples.Snapshot(UseCase, new HashSet<string> { Model.Text }, RequestedAt, About);

        var nodes = events.OfType<NodeUpserted>().ToList();
        nodes.Count.ShouldBe(2);
        nodes.ShouldAllBe(n => n.Values!.Keys.SequenceEqual(new[] { Model.Text }));
    }

    [Fact]
    public void Writes_the_notes_on_the_node_before_their_relations()
    {
        var events = Samples.Snapshot(UseCase, new HashSet<string>(Model.NoteProperties), RequestedAt, About);

        var notes = Samples.NodeIds(UseCase);
        events.Take(notes.Count).Select(e => ((NodeUpserted)e).NodeId).ShouldBe(notes);
        var relations = events.Skip(notes.Count).Cast<RelationUpserted>().ToList();
        relations.Select(r => r.Subject).ShouldBe(notes);
        relations.ShouldAllBe(r => r.Predicate == Model.IsAbout && r.Object == About);
    }

    [Fact]
    public void Sends_the_same_values_each_time()
    {
        var all = new HashSet<string>(Model.NoteProperties);

        var once = Samples.Snapshot(UseCase, all, RequestedAt, About).OfType<NodeUpserted>().Select(n => n.Values!);
        var again = Samples.Snapshot(UseCase, all, RequestedAt, About).OfType<NodeUpserted>().Select(n => n.Values!);

        once.Zip(again).ShouldAllBe(p => p.First.OrderBy(v => v.Key).SequenceEqual(p.Second.OrderBy(v => v.Key)));
    }

    [Fact]
    public void Names_the_same_nodes_each_time_and_others_per_use_case()
    {
        Samples.NodeId(UseCase, "sample-1").ShouldBe(Samples.NodeId(UseCase, "sample-1"));
        Samples.NodeId(UseCase, "sample-1").ShouldNotBe(Samples.NodeId(Guid.NewGuid(), "sample-1"));
        Samples.NodeIds(UseCase).ShouldContain(Samples.NodeId(UseCase, "sample-2"));
    }
}
