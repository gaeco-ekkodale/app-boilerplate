// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Confluent.Kafka;

namespace Gaeco.Boilerplate.Api.Platform;

/// <summary>
/// The broker and the app's login: the Keycloak client <c>app-&lt;slug&gt;</c> from
/// <c>KEYCLOAK_CLIENT_ID</c> (fixed in the compose file) and <c>KEYCLOAK_CLIENT_SECRET</c> (a generated
/// field of the env schema), and the section <c>Kafka</c> (<c>Kafka__Address</c> from <c>KAFKA_ADDRESS</c>,
/// <c>Kafka__TokenEndpoint</c>).
/// </summary>
public sealed record KafkaSettings(string Address, string TokenEndpoint, string ClientId, string ClientSecret)
{
    public const string ClientIdKey = "KEYCLOAK_CLIENT_ID";
    public const string ClientSecretKey = "KEYCLOAK_CLIENT_SECRET";

    /// <summary>Reads the settings; a missing value fails the start, not the first read.</summary>
    /// <exception cref="InvalidOperationException">A value is missing.</exception>
    public static KafkaSettings Read(IConfiguration configuration) => new(
        Required(configuration, "Kafka:Address"),
        Required(configuration, "Kafka:TokenEndpoint"),
        Required(configuration, ClientIdKey),
        Required(configuration, ClientSecretKey));

    /// <summary>A consumer group or transactional id of the app: <c>app-&lt;slug&gt;.&lt;purpose&gt;</c>.</summary>
    public string Id(string purpose) => $"{ClientId}.{purpose}";

    /// <summary>SASL/OAUTHBEARER with a token of the client's service account and the scope <c>kafka</c>.</summary>
    public void ApplyLogin(ClientConfig config)
    {
        config.SecurityProtocol = SecurityProtocol.SaslPlaintext; // SaslSsl where the listener uses TLS
        config.SaslMechanism = SaslMechanism.OAuthBearer;
        config.SaslOauthbearerMethod = SaslOauthbearerMethod.Oidc;
        config.SaslOauthbearerTokenEndpointUrl = TokenEndpoint;
        config.SaslOauthbearerClientId = ClientId;
        config.SaslOauthbearerClientSecret = ClientSecret;
        config.SaslOauthbearerScope = "kafka";
    }

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{key} is not set.");
}
