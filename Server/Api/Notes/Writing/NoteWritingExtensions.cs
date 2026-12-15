// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Notes.Writing;

namespace Gaeco.Boilerplate.Api;

/// <summary>The writing side of the notes example; needs <see cref="WritingExtensions.AddInboxWriting"/>.</summary>
public static class NoteWritingExtensions
{
    public static IServiceCollection AddNoteWriting(this IServiceCollection services)
    {
        services.AddSingleton<SampleSignal>();
        services.AddHostedService<SamplePublisher>();
        return services;
    }

    public static void MapNoteWriting(this RouteGroupBuilder useCase) => useCase.MapNoteWriteEndpoints();
}
