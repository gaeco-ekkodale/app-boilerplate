// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Security.Claims;
using Gaeco.Access.Projection;
using ContractRights = Gaeco.Access.Contracts.AccessRights;

namespace Gaeco.Boilerplate.Api.Rights;

/// <summary>The properties of one classification that may be read and written; empty sets for none.</summary>
public sealed record PropertyRights(IReadOnlySet<string> Readable, IReadOnlySet<string> Writable)
{
    public static PropertyRights None { get; } = new(new HashSet<string>(), new HashSet<string>());

    /// <summary>Read on the classification: any of its properties may be read.</summary>
    public bool MayRead => Readable.Count > 0;

    /// <summary>Write on the classification: any of its properties may be written.</summary>
    public bool MayWrite => Writable.Count > 0;

    /// <summary>
    /// The properties of the classification for each right, as the strongest right of any entry;
    /// an unknown right belongs to a newer contract and counts as none.
    /// </summary>
    public static PropertyRights Of(IEnumerable<(string Property, string Right)> rights)
    {
        var readable = new HashSet<string>(StringComparer.Ordinal);
        var writable = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (property, right) in rights)
        {
            if (!ContractRights.IsKnown(right))
                continue;
            readable.Add(property);
            if (right == ContractRights.Write)
                writable.Add(property);
        }
        return new(readable, writable);
    }
}

/// <summary>
/// The rights in a use case, from the access projection. Ask only once <see cref="RightsFeed.CaughtUp"/>:
/// before, a missing right may just not be read yet.
/// </summary>
public sealed class Permissions(IAccessCatalog catalog)
{
    /// <summary>The user's groups as paths (e.g. <c>/Planners</c>), from Keycloak's group membership mapper.</summary>
    public const string GroupsClaim = "groups";

    /// <summary>What the user may do: the strongest right of any of the user's groups in the use case.</summary>
    public async Task<PropertyRights> OfUserAsync(ClaimsPrincipal user, Guid useCaseId, string classification, CancellationToken ct)
    {
        var groups = await catalog.ResolveUserGroupIdsAsync(user.FindAll(GroupsClaim).Select(c => c.Value), ct);
        if (groups.Count == 0)
            return PropertyRights.None;
        var rights = await catalog.GetEffectiveRightsAsync(useCaseId, groups, classification, ct);
        return PropertyRights.Of(rights.Select(r => (r.PropertyIdentifier, r.Right)));
    }

    /// <summary>
    /// What the use case may do: all its user groups together. This is what the router checks; the app
    /// uses it for writes no user makes, e.g. an import from its own source.
    /// </summary>
    public async Task<PropertyRights> OfUseCaseAsync(Guid useCaseId, string classification, CancellationToken ct)
    {
        var rights = new List<(string, string)>();
        await foreach (var entry in catalog.StreamRightsAsync(useCaseId, classificationIdentifiers: [classification], cancellationToken: ct))
            rights.AddRange(entry.Properties.Select(p => (p.PropertyIdentifier, p.Right)));
        return PropertyRights.Of(rights);
    }
}
