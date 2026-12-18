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
using Microsoft.EntityFrameworkCore;

// The app's own table of the notes example.
namespace Gaeco.Boilerplate.Api.Data;

public sealed partial class AppDb
{
    public DbSet<SampleRequest> SampleRequests => Set<SampleRequest>();

    partial void OnModelCreatingSamples(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<SampleRequest>(e =>
        {
            e.ToTable("sample_request");
            e.HasKey(x => x.UseCaseId);
            e.Property(x => x.UseCaseId).HasColumnName("use_case_id");
            e.Property(x => x.RequestedBy).HasColumnName("requested_by");
            e.Property(x => x.RequestedAt).HasColumnName("requested_at");
            e.Property(x => x.NodeId).HasColumnName("node_id");
            e.Property(x => x.SentProperties).HasColumnName("sent_properties");
            e.Property(x => x.SentAt).HasColumnName("sent_at");
            e.Property(x => x.BatchId).HasColumnName("batch_id");
        });
}
