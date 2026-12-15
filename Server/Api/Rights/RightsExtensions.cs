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
using Gaeco.Boilerplate.Api.Rights;
using Gaeco.Access.Projection;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// The access rights with <c>Gaeco.Access.Projection</c>, in the app's database (<c>AppDb.Rights.cs</c>):
/// what a user may read and write, and what a use case may write. The router checks only the use case;
/// the app checks the user, so nobody writes through the rights of the whole use case.
/// </summary>
public static class RightsExtensions
{
    public static WebApplicationBuilder AddAccessRights(this WebApplicationBuilder builder, KafkaSettings kafka)
    {
        var services = builder.Services;
        services.AddAccessProjection<AppDb>(o =>
        {
            o.ConsumerGroup = kafka.Id("access");
            o.BootstrapServers = kafka.Address;
            o.ConfigureKafka = kafka.ApplyLogin;
        });
        services.AddAccessProjectionHandler<RightsChangedHandler>();
        services.AddSingleton<RightsFeed>();
        services.AddSingleton<IProgressSource>(sp => sp.GetRequiredService<RightsFeed>());
        services.AddScoped<Permissions>();
        return builder;
    }
}
