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
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Rights;

namespace Gaeco.Boilerplate.Api.Tests.Notes;

public class NodeNamesTests
{
    private const string Building = "https://example.org/ibpdi/Building";
    private const string Name = "https://example.org/ibpdi/Building/Name";
    private const string StreetName = "https://example.org/ibpdi/Building/StreetName";

    private static GraphNode Node(string classification, Dictionary<string, string?> values) =>
        new("n1", classification, 1, values, "c1", DateTimeOffset.UnixEpoch);

    private static PropertyRights Reads(params string[] properties) => new(properties.ToHashSet(), new HashSet<string>());

    [Theory]
    [InlineData("https://example.org/x/Building/Name", true)]
    [InlineData("https://example.org/x#name", true)]
    [InlineData("https://example.org/x/StreetName", false)]
    [InlineData("name", true)]
    public void Knows_a_name_property_by_its_last_segment(string identifier, bool isName) =>
        NodeNames.IsName(identifier).ShouldBe(isName);

    [Fact]
    public void Shows_the_readable_name_of_a_node()
    {
        var node = Node(Building, new() { [StreetName] = "Main Street", [Name] = "HQ" });

        NodeNames.Of(node, Reads(Name, StreetName)).ShouldBe("HQ");
        NodeNames.Of(node, Reads(StreetName)).ShouldBeNull();
    }

    [Fact]
    public void Shows_a_note_by_its_title_or_the_start_of_its_text()
    {
        var text = new string('x', 80);

        NodeNames.Of(Node(Model.Note, new() { [Model.Title] = "Leak", [Model.Text] = text }), Reads(Model.Title, Model.Text)).ShouldBe("Leak");
        NodeNames.Of(Node(Model.Note, new() { [Model.Text] = text }), Reads(Model.Title, Model.Text)).ShouldBe($"{new string('x', 60)}…");
    }
}
