// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using Gaeco.Boilerplate.Api.Reading.Own;
using Microsoft.EntityFrameworkCore;

// The tables of the app's own reader. OwnGraphStore writes them with SQL; OwnGraphReader queries them.
namespace Gaeco.Boilerplate.Api.Data;

public sealed partial class AppDb
{
    public IQueryable<OwnUseCase> OwnUseCases => Set<OwnUseCase>().AsNoTracking();
    public IQueryable<OwnNode> OwnNodes => Set<OwnNode>().AsNoTracking();
    public IQueryable<OwnRelation> OwnRelations => Set<OwnRelation>().AsNoTracking();
    public IQueryable<OwnBatch> OwnBatches => Set<OwnBatch>().AsNoTracking();
    public IQueryable<OwnCheckpoint> OwnCheckpoints => Set<OwnCheckpoint>().AsNoTracking();

    partial void OnModelCreatingOwnReading(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OwnUseCase>(e =>
        {
            e.ToTable("own_use_case");
            e.HasKey(x => x.UseCaseId);
            e.Property(x => x.UseCaseId).HasColumnName("use_case_id");
            e.Property(x => x.Name).HasColumnName("name");
            e.Property(x => x.Generation).HasColumnName("generation");
        });
        modelBuilder.Entity<OwnNode>(e =>
        {
            e.ToTable("own_node");
            e.HasKey(x => new { x.UseCaseId, x.NodeId });
            e.HasIndex(x => new { x.UseCaseId, x.Classification });
            e.Property(x => x.UseCaseId).HasColumnName("use_case_id");
            e.Property(x => x.NodeId).HasColumnName("node_id").UseCollation("C");
            e.Property(x => x.Classification).HasColumnName("classification").UseCollation("C");
            e.Property(x => x.Status).HasColumnName("status");
            e.Property(x => x.Version).HasColumnName("version");
            e.Property(x => x.Values).HasColumnName("property_values").HasColumnType("jsonb");
            e.Property(x => x.CausedBy).HasColumnName("caused_by");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.Generation).HasColumnName("generation");
        });
        modelBuilder.Entity<OwnRelation>(e =>
        {
            e.ToTable("own_relation");
            e.HasKey(x => new { x.UseCaseId, x.Subject, x.Predicate, x.Object });
            e.HasIndex(x => new { x.UseCaseId, x.Object });
            e.Property(x => x.UseCaseId).HasColumnName("use_case_id");
            e.Property(x => x.Subject).HasColumnName("subject").UseCollation("C");
            e.Property(x => x.Predicate).HasColumnName("predicate").UseCollation("C");
            e.Property(x => x.Object).HasColumnName("object").UseCollation("C");
            e.Property(x => x.Generation).HasColumnName("generation");
        });
        modelBuilder.Entity<OwnBatch>(e =>
        {
            e.ToTable("own_batch");
            e.HasKey(x => new { x.UseCaseId, x.BatchId });
            e.Property(x => x.UseCaseId).HasColumnName("use_case_id");
            e.Property(x => x.BatchId).HasColumnName("batch_id").UseCollation("C");
            e.Property(x => x.Nodes).HasColumnName("nodes");
            e.Property(x => x.Relations).HasColumnName("relations");
            e.Property(x => x.Conflicts).HasColumnName("conflicts");
            e.Property(x => x.Generation).HasColumnName("generation");
        });
        modelBuilder.Entity<OwnCheckpoint>(e =>
        {
            e.ToTable("own_checkpoint");
            e.HasKey(x => x.Topic);
            e.Property(x => x.Topic).HasColumnName("topic").UseCollation("C");
            e.Property(x => x.TopicId).HasColumnName("topic_id");
            e.Property(x => x.NextOffset).HasColumnName("next_offset");
            e.Property(x => x.Generation).HasColumnName("generation");
            e.Property(x => x.Rebuilding).HasColumnName("rebuilding");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        });
    }
}
