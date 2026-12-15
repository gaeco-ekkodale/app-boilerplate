// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Progress;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// The progress hub <c>/hubs/progress</c> with the event <c>ProgressChanged</c>: how far the app is
/// behind what it reads. Remove the folder and its two lines in Program.cs for an app without a UI.
/// </summary>
public static class ProgressExtensions
{
    public static IServiceCollection AddProgressHub(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<ConsumptionProgress>();
        services.AddHostedService<ProgressBroadcastWorker>();
        return services;
    }

    /// <summary>Without login: it carries only counts, see <see cref="ProgressHub"/>.</summary>
    public static void MapProgressHub(this IEndpointRouteBuilder app) => app.MapHub<ProgressHub>("/hubs/progress");
}
