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

/// <summary>The assigned use cases, the reference pattern of the platform guide (05, "Assigned use cases").</summary>
public static class UseCaseEndpoints
{
    /// <summary>
    /// Maps <c>GET /api/use-cases</c> and returns the group <c>/api/use-cases/{useCaseId}</c> for the
    /// routes of one use case: 503 with <c>Retry-After</c> while the assigned use cases are not known,
    /// 403 for one not assigned.
    /// </summary>
    public static RouteGroupBuilder MapUseCaseEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        api.MapGet("/use-cases", (AssignedUseCases assigned, IGraphReader reader, CancellationToken ct) =>
            assigned.ListAsync(reader, ct));

        return api.MapGroup("/use-cases/{useCaseId:guid}")
            .AddEndpointFilter<AssignedUseCaseFilter>();
    }

    /// <summary>A 503 with <c>Retry-After</c>: something the answer depends on is not read to its end yet.</summary>
    public static IResult NotReadYet(HttpContext http, string detail)
    {
        http.Response.Headers.RetryAfter = AssignedUseCases.RetryAfterSeconds.ToString();
        return TypedResults.Problem(detail, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
