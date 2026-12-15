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
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// What every part of the server builds on: the app's identity and Kafka login, its database, the
/// login of the users and the CORS policy of the plugin.
/// </summary>
public static class PlatformExtensions
{
    /// <summary>Registers the platform part; a missing setting fails the start.</summary>
    public static KafkaSettings AddPlatform(this WebApplicationBuilder builder)
    {
        var kafka = KafkaSettings.Read(builder.Configuration);
        builder.Services.AddSingleton(kafka);

        builder.Services.AddDbContext<AppDb>(o => o.UseNpgsql(
            builder.Configuration.GetConnectionString("App") ?? throw new InvalidOperationException("ConnectionStrings:App is not set.")));

        // Users: tokens of the realm whose aud names the app's own client; its roles from resource_access.
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.Authority = builder.Configuration["Keycloak:Authority"] ?? throw new InvalidOperationException("Keycloak:Authority is not set.");
            o.Audience = kafka.ClientId;
            o.RequireHttpsMetadata = false;
            o.MapInboundClaims = false;
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    ClientRoles.AddTo(context.Principal!, kafka.ClientId);
                    return Task.CompletedTask;
                },
            };
        });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(ClientRoles.Editor, policy => policy.RequireRole(ClientRoles.Editor));

        // The plugin is served from another origin; it sends its token in a header, never cookies.
        builder.Services.AddCors(o => o.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));
        builder.Services.AddHealthChecks();
        return kafka;
    }

    /// <summary>The middleware of the platform part and <c>/health</c>.</summary>
    public static void UsePlatform(this WebApplication app)
    {
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks("/health");
    }

    /// <summary>Brings the database to the latest migration; the server migrates at every start.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDb>().Database.MigrateAsync();
    }
}
