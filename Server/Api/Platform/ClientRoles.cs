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
using System.Text.Json;

namespace Gaeco.Boilerplate.Api.Platform;

/// <summary>
/// The roles of the app's own client in the access token, <c>resource_access.app-&lt;name&gt;.roles</c>:
/// <c>user</c> for everyone who may open the plugin, and the roles of the labels
/// <c>app.client.role.&lt;role&gt;</c>.
/// </summary>
public static class ClientRoles
{
    public const string ResourceAccessClaim = "resource_access";

    /// <summary>The role of the label <c>app.client.role.editor</c>: may write through the app.</summary>
    public const string Editor = "editor";

    /// <summary>The roles of <paramref name="clientId"/>; none for a missing or malformed claim.</summary>
    public static IReadOnlyList<string> Of(ClaimsPrincipal user, string clientId)
    {
        var roles = new List<string>();
        foreach (var claim in user.FindAll(ResourceAccessClaim))
        {
            try
            {
                using var json = JsonDocument.Parse(claim.Value);
                if (json.RootElement.ValueKind == JsonValueKind.Object
                    && json.RootElement.TryGetProperty(clientId, out var client)
                    && client.ValueKind == JsonValueKind.Object
                    && client.TryGetProperty("roles", out var list)
                    && list.ValueKind == JsonValueKind.Array)
                {
                    roles.AddRange(list.EnumerateArray()
                        .Where(role => role.ValueKind == JsonValueKind.String)
                        .Select(role => role.GetString()!));
                }
            }
            catch (JsonException)
            {
                // Not a JSON object: no roles.
            }
        }

        return roles;
    }

    /// <summary>Adds the roles as role claims, so that <c>RequireRole</c> sees them.</summary>
    public static void AddTo(ClaimsPrincipal user, string clientId)
    {
        var roles = Of(user, clientId);
        if (roles.Count > 0)
            user.AddIdentity(new ClaimsIdentity(
                roles.Select(role => new Claim(ClaimTypes.Role, role)), ResourceAccessClaim, ClaimTypes.Name, ClaimTypes.Role));
    }
}
