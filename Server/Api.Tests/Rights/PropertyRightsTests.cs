// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Rights;

namespace Gaeco.Boilerplate.Api.Tests.Rights;

public class PropertyRightsTests
{
    [Fact]
    public void Write_includes_read_and_the_strongest_right_counts()
    {
        var rights = PropertyRights.Of([("a", "Read"), ("a", "Write"), ("b", "Read")]);

        rights.Readable.ShouldBe(["a", "b"], ignoreOrder: true);
        rights.Writable.ShouldBe(["a"]);
        rights.MayRead.ShouldBeTrue();
        rights.MayWrite.ShouldBeTrue();
    }

    [Fact]
    public void An_unknown_right_counts_as_none()
    {
        var rights = PropertyRights.Of([("a", "Admin")]);

        rights.MayRead.ShouldBeFalse();
        rights.MayWrite.ShouldBeFalse();
    }
}
