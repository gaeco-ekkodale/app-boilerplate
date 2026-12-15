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

    [Fact]
    public void Sends_only_the_writable_properties()
    {
        var events = Samples.Snapshot(UseCase, new HashSet<string> { Model.Title });

        var nodes = events.OfType<NodeUpserted>().ToList();
        nodes.Count.ShouldBe(3);
        nodes.ShouldAllBe(n => n.Values!.Keys.SequenceEqual(new[] { Model.Title }));
    }

    [Fact]
    public void Writes_the_nodes_before_the_relations_that_use_them()
    {
        var events = Samples.Snapshot(UseCase, new HashSet<string>(Model.NoteProperties));

        events.Take(3).ShouldAllBe(e => e is NodeUpserted);
        events.Skip(3).ShouldAllBe(e => e is RelationUpserted);
        var nodeIds = events.OfType<NodeUpserted>().Select(n => n.NodeId).ToHashSet();
        events.OfType<RelationUpserted>().ShouldAllBe(r => nodeIds.Contains(r.Subject) && nodeIds.Contains(r.Object) && r.Predicate == Model.Follows);
    }

    [Fact]
    public void Names_the_same_nodes_each_time_and_others_per_use_case()
    {
        Samples.NodeId(UseCase, "sample-1").ShouldBe(Samples.NodeId(UseCase, "sample-1"));
        Samples.NodeId(UseCase, "sample-1").ShouldNotBe(Samples.NodeId(Guid.NewGuid(), "sample-1"));
    }
}
