// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Security.Claims;
using Gaeco.Boilerplate.Api.Platform;
using Microsoft.Extensions.Configuration;

namespace Gaeco.Boilerplate.Api.Tests.Platform;

public class KafkaSettingsTests
{
    private static IConfiguration Configuration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();

    private static readonly (string, string?)[] Complete =
    [
        ("Kafka:Address", "broker:29092"),
        ("Kafka:TokenEndpoint", "http://keycloak/realms/gaeco/protocol/openid-connect/token"),
        (KafkaSettings.ClientIdKey, "app-boilerplate"),
        (KafkaSettings.ClientSecretKey, "secret"),
    ];

    [Fact]
    public void Reads_the_client_and_derives_the_ids()
    {
        var kafka = KafkaSettings.Read(Configuration(Complete));

        kafka.Id("graph").ShouldBe("app-boilerplate.graph");
    }

    [Theory]
    [InlineData(KafkaSettings.ClientIdKey)]
    [InlineData(KafkaSettings.ClientSecretKey)]
    [InlineData("Kafka:TokenEndpoint")]
    public void A_missing_value_fails_the_start(string missing)
    {
        var values = Complete.Where(v => v.Item1 != missing).ToArray();

        Should.Throw<InvalidOperationException>(() => KafkaSettings.Read(Configuration(values)))
            .Message.ShouldContain(missing);
    }
}

public class ClientRolesTests
{
    private static ClaimsPrincipal User(string resourceAccess) =>
        new(new ClaimsIdentity([new Claim(ClientRoles.ResourceAccessClaim, resourceAccess)], "test"));

    [Fact]
    public void Takes_only_the_roles_of_the_own_client()
    {
        var user = User("""{"app-boilerplate":{"roles":["user","editor"]},"app-instance":{"roles":["admin"]}}""");

        ClientRoles.AddTo(user, "app-boilerplate");

        user.IsInRole("editor").ShouldBeTrue();
        user.IsInRole("user").ShouldBeTrue();
        user.IsInRole("admin").ShouldBeFalse();
    }

    [Theory]
    [InlineData("""{"app-instance":{"roles":["editor"]}}""")]
    [InlineData("""{"app-boilerplate":{"roles":"editor"}}""")]
    [InlineData("not json")]
    public void Gives_no_role_without_a_role_list_of_the_own_client(string resourceAccess) =>
        ClientRoles.Of(User(resourceAccess), "app-boilerplate").ShouldBeEmpty();
}
