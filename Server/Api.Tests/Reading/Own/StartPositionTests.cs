// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Reading.Own;

namespace Gaeco.Boilerplate.Api.Tests.Reading.Own;

public class StartPositionTests
{
    private static OwnCheckpoint Saved(long next, string? topicId = "id-1") => new() { Topic = "t", TopicId = topicId, NextOffset = next };

    [Fact]
    public void Reads_on_at_the_saved_position() =>
        OwnGraphConsumer.ReadAnewBecause(Saved(40), "id-1", low: 0, high: 50, retainedFrom: 10).ShouldBeNull();

    [Fact]
    public void Reads_on_at_the_end_however_old() =>
        OwnGraphConsumer.ReadAnewBecause(Saved(50), "id-1", low: 0, high: 50, retainedFrom: 50).ShouldBeNull();

    [Fact]
    public void Reads_anew_without_a_saved_position() =>
        OwnGraphConsumer.ReadAnewBecause(null, "id-1", 0, 50, 0).ShouldNotBeNull();

    [Fact]
    public void Reads_anew_a_recreated_topic() =>
        OwnGraphConsumer.ReadAnewBecause(Saved(40), "id-2", 0, 50, 0).ShouldNotBeNull().ShouldContain("recreated");

    [Theory]
    [InlineData(60)]
    [InlineData(5)]
    public void Reads_anew_from_a_position_outside_the_partition(long next) =>
        OwnGraphConsumer.ReadAnewBecause(Saved(next), "id-1", low: 10, high: 50, retainedFrom: 10).ShouldNotBeNull().ShouldContain("outside");

    [Fact]
    public void Reads_anew_when_unread_messages_are_older_than_the_tombstone_retention() =>
        OwnGraphConsumer.ReadAnewBecause(Saved(20), "id-1", low: 0, high: 50, retainedFrom: 30).ShouldNotBeNull().ShouldContain("older");
}
