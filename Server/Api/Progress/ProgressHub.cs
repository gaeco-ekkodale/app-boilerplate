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
using Microsoft.AspNetCore.SignalR;

namespace Gaeco.Boilerplate.Api.Progress;

/// <summary>
/// <c>/hubs/progress</c>: tells the clients how far the app is behind the topics it reads. Without
/// login: a browser cannot put headers on a web socket handshake, and the messages carry only counts.
/// </summary>
public sealed class ProgressHub(ConsumptionProgress progress) : Hub
{
    /// <summary>Client method invoked with every <see cref="ProgressStream"/>.</summary>
    public const string ProgressChangedEvent = "ProgressChanged";

    /// <summary>Sends the current state to a new client, which otherwise waits for the next change.</summary>
    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync(ProgressChangedEvent, progress.Snapshot());
        await base.OnConnectedAsync();
    }
}
