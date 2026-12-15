// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Data;
using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Boilerplate.Api.Reading;
using Gaeco.Boilerplate.Api.Reading.Projections;
using Gaeco.Graph.Projection;
using Gaeco.UseCase.Projection;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// Reading with the projection packages: <c>Gaeco.UseCase.Projection</c> keeps the use cases,
/// <c>Gaeco.Graph.Projection</c> the state topics of the use cases assigned to the app, both in the
/// app's database (<c>AppDb.Projections.cs</c>). The packages follow the Robust reading profile.
/// </summary>
public static class ProjectionReadingExtensions
{
    public static WebApplicationBuilder AddGraphReadingWithProjections(this WebApplicationBuilder builder, KafkaSettings kafka)
    {
        var services = builder.Services;
        services.AddUseCaseProjection<AppDb>(o =>
        {
            o.ConsumerGroup = kafka.Id("usecase");
            o.BootstrapServers = kafka.Address;
            o.ConfigureKafka = kafka.ApplyLogin;
        });
        services.AddGraphProjection<AppDb>(o =>
        {
            o.ConsumerGroup = kafka.Id("graph");
            o.BootstrapServers = kafka.Address;
            o.ConfigureKafka = kafka.ApplyLogin;
        });

        services.AddSingleton<ProjectionGraphFeed>();
        services.AddSingleton<IGraphFeed>(sp => sp.GetRequiredService<ProjectionGraphFeed>());
        services.AddSingleton<IProgressSource>(sp => sp.GetRequiredService<ProjectionGraphFeed>());
        services.AddScoped<IGraphReader, ProjectionGraphReader>();
        services.AddAssignedUseCases();
        return builder;
    }
}
