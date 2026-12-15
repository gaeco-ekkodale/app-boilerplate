// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Access.Projection;
using Microsoft.EntityFrameworkCore;

// The tables of the access projection; it writes them, the app only queries them.
namespace Gaeco.Boilerplate.Api.Data;

public sealed partial class AppDb
{
    partial void OnModelCreatingRights(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyAccessProjection(tablePrefix: "access_");
}
