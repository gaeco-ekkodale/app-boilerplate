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
using Gaeco.Boilerplate.Api.Writing;

namespace Gaeco.Boilerplate.Api;

/// <summary>
/// Writing graph data into the app's inbox <c>ekkodale.gaeco.graph.inbox.app-&lt;slug&gt;</c> (label
/// <c>app.client.inbox</c>). Remove the folder, this line in Program.cs and the label for an app that
/// only reads.
/// </summary>
public static class WritingExtensions
{
    public static WebApplicationBuilder AddInboxWriting(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<GraphWriter>();
        return builder;
    }
}
