// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api;

// Each part is one folder and its lines here; README.md, "Remove what you don't need".
var builder = WebApplication.CreateBuilder(args);

// The app's identity (KEYCLOAK_CLIENT_ID/SECRET), Kafka login, database and user login.
var kafka = builder.AddPlatform();

// Reading the graph: keep ONE of the two lines, delete the other reader's folder and recreate the migrations.
builder.AddGraphReadingWithProjections(kafka);   // Reading/Projections: the projection packages
// builder.AddGraphReadingOwn();                 // Reading/Own: the app's own Kafka consumer

// What users and use cases may read and write: Gaeco.Access.Projection.
builder.AddAccessRights(kafka);

// Writing into the app's inbox, and the writing side of the example.
builder.AddInboxWriting();
builder.Services.AddNoteWriting();

// The progress hub /hubs/progress.
builder.Services.AddProgressHub();

var app = builder.Build();
app.UsePlatform();

var useCase = app.MapUseCases();
useCase.MapNoteReading();
useCase.MapNoteWriting();
app.MapProgressHub();

await app.MigrateDatabaseAsync();
await app.RunAsync();
