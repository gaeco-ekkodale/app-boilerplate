// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

namespace Gaeco.Boilerplate.Api.Reading;

/// <summary>
/// Runs a route that names a use case (<c>{useCaseId}</c>) only if it is assigned to the app: 503 with
/// <c>Retry-After</c> while the assigned use cases are not known yet, 403 for one not assigned. The tables
/// may still hold the rows of a withdrawn use case, and the router refuses writes into it.
/// </summary>
public sealed class AssignedUseCaseFilter(AssignedUseCases assigned) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var useCaseId = Guid.Parse((string)context.HttpContext.GetRouteValue("useCaseId")!);
        if (!assigned.Listed)
        {
            context.HttpContext.Response.Headers.RetryAfter = AssignedUseCases.RetryAfterSeconds.ToString();
            return TypedResults.Problem(
                "The app is still reading the use cases assigned to it.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        if (assigned.Contains(useCaseId))
            return await next(context);

        return TypedResults.Problem(
            assigned.Ids.Count == 0
                ? "No use case is assigned to the app. An admin assigns use cases to the app in PlatformConfig."
                : $"The app is not assigned to use case {useCaseId}. An admin assigns use cases to the app in PlatformConfig.",
            statusCode: StatusCodes.Status403Forbidden);
    }
}
