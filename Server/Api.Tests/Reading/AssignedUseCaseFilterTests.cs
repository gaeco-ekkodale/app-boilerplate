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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;

namespace Gaeco.Boilerplate.Api.Tests.Reading;

public class AssignedUseCaseFilterTests
{
    private static readonly Guid Assigned = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Other = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly object EndpointResult = new();

    private static AssignedUseCases UseCases(bool listed, params Guid[] assigned)
    {
        var feed = Substitute.For<IGraphFeed>();
        feed.Assigned.Returns(new AssignedState(listed, assigned));
        return new AssignedUseCases(feed);
    }

    private static async Task<(object? Result, HttpContext Http)> Invoke(AssignedUseCases useCases, Guid useCaseId)
    {
        var http = new DefaultHttpContext();
        http.Request.RouteValues["useCaseId"] = useCaseId.ToString();
        var result = await new AssignedUseCaseFilter(useCases).InvokeAsync(
            new DefaultEndpointFilterInvocationContext(http), _ => ValueTask.FromResult<object?>(EndpointResult));
        return (result, http);
    }

    [Fact]
    public async Task Runs_the_endpoint_for_an_assigned_use_case() =>
        (await Invoke(UseCases(true, Assigned), Assigned)).Result.ShouldBeSameAs(EndpointResult);

    [Fact]
    public async Task Refuses_a_use_case_not_assigned_with_403() =>
        (await Invoke(UseCases(true, Assigned), Other)).Result
            .ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);

    [Fact]
    public async Task Refuses_with_403_when_no_use_case_is_assigned()
    {
        var problem = (await Invoke(UseCases(true), Assigned)).Result.ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        problem.ProblemDetails.Detail.ShouldStartWith("No use case is assigned");
    }

    [Fact]
    public async Task Answers_503_with_retry_after_while_the_use_cases_are_not_listed()
    {
        var (result, http) = await Invoke(UseCases(false, Assigned), Assigned);

        result.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status503ServiceUnavailable);
        http.Response.Headers.RetryAfter.ToString().ShouldBe(AssignedUseCases.RetryAfterSeconds.ToString());
    }

    [Fact]
    public void Lists_a_use_case_without_a_name_row_by_its_id()
    {
        var named = AssignedUseCases.Named([Other, Assigned], new Dictionary<Guid, string> { [Assigned] = "Demo" });

        named.ShouldBe([new AssignedUseCase(Other, Other.ToString()), new AssignedUseCase(Assigned, "Demo")]);
    }
}
