// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Gaeco.Boilerplate.Api.Data;

/// <summary>
/// The app's database. Each part adds its tables in a file <c>AppDb.&lt;Part&gt;.cs</c> of its own folder,
/// so deleting the folder removes them without a change here; then add a migration.
/// </summary>
public sealed partial class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        OnModelCreatingProjectionReading(modelBuilder);
        OnModelCreatingOwnReading(modelBuilder);
        OnModelCreatingRights(modelBuilder);
        OnModelCreatingNotes(modelBuilder);
        OnModelCreatingSamples(modelBuilder);
    }

    /// <summary>Reading/Projections: the tables of the projection packages.</summary>
    partial void OnModelCreatingProjectionReading(ModelBuilder modelBuilder);

    /// <summary>Reading/Own: the tables of the app's own reader.</summary>
    partial void OnModelCreatingOwnReading(ModelBuilder modelBuilder);

    /// <summary>Rights: the tables of the access projection.</summary>
    partial void OnModelCreatingRights(ModelBuilder modelBuilder);

    /// <summary>Notes: the replies, the app's own data.</summary>
    partial void OnModelCreatingNotes(ModelBuilder modelBuilder);

    /// <summary>Notes/Writing: the requests for samples.</summary>
    partial void OnModelCreatingSamples(ModelBuilder modelBuilder);
}

/// <summary>For <c>dotnet ef migrations add</c>, which needs no running app and no login.</summary>
public sealed class AppDbFactory : IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost").Options);
}
