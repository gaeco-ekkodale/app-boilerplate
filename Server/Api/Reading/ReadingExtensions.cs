// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Reading;

namespace Gaeco.Boilerplate.Api;

/// <summary>What both readers share: the assigned use cases and their routes.</summary>
public static class ReadingExtensions
{
    internal static IServiceCollection AddAssignedUseCases(this IServiceCollection services) =>
        services.AddSingleton<AssignedUseCases>();

    /// <inheritdoc cref="UseCaseEndpoints.MapUseCaseEndpoints"/>
    public static RouteGroupBuilder MapUseCases(this IEndpointRouteBuilder app) => app.MapUseCaseEndpoints();
}
