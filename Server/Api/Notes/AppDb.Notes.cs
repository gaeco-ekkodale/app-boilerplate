// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Notes;
using Microsoft.EntityFrameworkCore;

namespace Gaeco.Boilerplate.Api.Data;

public sealed partial class AppDb
{
    public DbSet<Reply> Replies => Set<Reply>();

    partial void OnModelCreatingNotes(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Reply>(e =>
        {
            e.ToTable("reply");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.NoteId).HasColumnName("note_id");
            e.Property(x => x.AuthorId).HasColumnName("author_id");
            e.Property(x => x.Author).HasColumnName("author");
            e.Property(x => x.Text).HasColumnName("text");
            e.Property(x => x.Created).HasColumnName("created");
            e.Property(x => x.Edited).HasColumnName("edited");
            e.HasIndex(x => x.NoteId);
        });
}
