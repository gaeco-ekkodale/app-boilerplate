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

/// <summary>An assigned use case; <see cref="Name"/> is its ID while no name is known for it.</summary>
public sealed record AssignedUseCase(Guid Id, string Name);

/// <summary>The answer of <c>GET /api/use-cases</c>; <see cref="Listed"/> is false while the assigned use cases are not known yet.</summary>
public sealed record AssignedUseCaseList(bool Listed, IReadOnlyList<AssignedUseCase> UseCases);

/// <summary>
/// The use cases assigned to the app in PlatformConfig: the state topics its Kafka login sees, as the
/// reader lists them. The app shows and writes only these; the router refuses writes into others.
/// </summary>
public sealed class AssignedUseCases(IGraphFeed feed)
{
    /// <summary>The <c>Retry-After</c> of a 503 while something is still being read.</summary>
    public const int RetryAfterSeconds = 5;

    /// <summary>Whether the reader knows the assigned use cases since the start.</summary>
    public bool Listed => feed.Assigned.Listed;

    public IReadOnlyCollection<Guid> Ids => feed.Assigned.UseCases;

    public bool Contains(Guid useCaseId) => Ids.Contains(useCaseId);

    public async Task<AssignedUseCaseList> ListAsync(IGraphReader reader, CancellationToken ct)
    {
        var current = feed.Assigned;
        var ids = current.UseCases.ToList();
        return new(current.Listed, Named(ids, await reader.UseCaseNamesAsync(ids, ct)));
    }

    /// <summary>The use cases by name; one without a name is named by its ID.</summary>
    public static IReadOnlyList<AssignedUseCase> Named(IEnumerable<Guid> ids, IReadOnlyDictionary<Guid, string> names) =>
    [
        .. ids
            .Select(id => new AssignedUseCase(id, names.GetValueOrDefault(id) is { Length: > 0 } name ? name : id.ToString()))
            .OrderBy(u => u.Name, StringComparer.CurrentCultureIgnoreCase),
    ];
}
