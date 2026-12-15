// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Reading.Own;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// Reading without the projection packages: the app's own consumer of the use case topic and the state
/// topics, with the standard Kafka client and the contract package <c>Gaeco.Graph.Contracts</c> for
/// the message bodies, into its own tables (<c>AppDb.Own.cs</c>). The same works in any language.
/// </summary>
public static class OwnReadingExtensions
{
    public static WebApplicationBuilder AddGraphReadingOwn(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddSingleton<OwnGraphFeed>();
        services.AddSingleton<IGraphFeed>(sp => sp.GetRequiredService<OwnGraphFeed>());
        services.AddSingleton<IProgressSource>(sp => sp.GetRequiredService<OwnGraphFeed>());
        services.AddScoped<OwnGraphStore>();
        services.AddScoped<IGraphReader, OwnGraphReader>();
        services.AddHostedService<OwnGraphConsumer>();
        services.AddAssignedUseCases();
        return builder;
    }
}
