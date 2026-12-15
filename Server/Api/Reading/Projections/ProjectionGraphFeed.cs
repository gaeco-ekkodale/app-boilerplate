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
using Gaeco.Graph.Contracts;
using Gaeco.Graph.Projection;
using Gaeco.UseCase.Projection;

namespace Gaeco.Boilerplate.Api.Reading.Projections;

/// <summary>The assigned use cases and the progress, as the projection packages report them.</summary>
public sealed class ProjectionGraphFeed(IUseCaseProjectionProgress useCases, IGraphProjectionProgress graph) : IGraphFeed, IProgressSource
{
    public AssignedState Assigned
    {
        get
        {
            var current = graph.Current;
            return new(current.Listed, current.UseCases);
        }
    }

    public bool IsCaughtUp(Guid useCaseId) =>
        graph.Current.Topics.TryGetValue(GraphTopics.Current(useCaseId), out var topic) && topic.CaughtUp;

    public event EventHandler? Changed
    {
        add
        {
            useCases.Changed += value;
            graph.Changed += value;
        }
        remove
        {
            useCases.Changed -= value;
            graph.Changed -= value;
        }
    }

    public IEnumerable<ProgressStream> Streams()
    {
        var useCase = useCases.Current;
        var nodes = graph.Current;
        return
        [
            new("useCases", useCase.Pending, useCase.Topics.Values.Sum(t => t.Position), null, useCase.LastError is not null, useCase.Rebuilding),
            new("graph", nodes.Pending, nodes.Topics.Values.Sum(t => t.Position), null, nodes.LastError is not null, nodes.Rebuilding),
        ];
    }
}
