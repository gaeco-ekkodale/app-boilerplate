// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Text.Json;
using Gaeco.Boilerplate.Api.Data;
using Gaeco.Graph.Contracts;
using Gaeco.UseCase.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;

namespace Gaeco.Boilerplate.Api.Reading.Own;

/// <summary>What one chunk read from one topic: the messages decoded, in order, and the position after them.</summary>
/// <param name="Topic">The use case topic or a state topic.</param>
/// <param name="Start">The saved position the chunk starts at.</param>
/// <param name="Next">The position after its last message.</param>
/// <param name="Events"><see cref="UseCaseEvent"/>s of the use case topic, <see cref="StateEvent"/>s of a state topic.</param>
internal sealed record TopicChunk(string Topic, long Start, long Next, IReadOnlyList<object> Events);

/// <summary>A save found another position than the chunk started from: another reader moved it.</summary>
internal sealed class PositionMovedException(string topic) : Exception($"The saved position of {topic} moved; reading starts over.");

/// <summary>
/// The tables of the own reader, written with plain SQL: the rows and the read position of a chunk in one
/// transaction, so a restart resumes exactly where the data ends.
/// </summary>
internal sealed class OwnGraphStore(AppDb db)
{
    public Task<OwnCheckpoint?> CheckpointAsync(string topic, CancellationToken ct) =>
        db.OwnCheckpoints.FirstOrDefaultAsync(c => c.Topic == topic, ct);

    /// <summary>Reads the topic anew from <paramref name="low"/> under the next generation; the rows stay readable meanwhile.</summary>
    public async Task StartRebuildAsync(string topic, string? topicId, long low, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO own_checkpoint (topic, topic_id, next_offset, generation, rebuilding, updated_at)
            VALUES ({topic}, {topicId}, {low}, 1, TRUE, now())
            ON CONFLICT (topic) DO UPDATE SET topic_id = EXCLUDED.topic_id, next_offset = EXCLUDED.next_offset,
                generation = own_checkpoint.generation + 1, rebuilding = TRUE, updated_at = now()
            """, ct);

    /// <summary>Applies the chunks of every topic in one transaction, each only if its saved position is still its start.</summary>
    /// <exception cref="PositionMovedException">A position moved; nothing is saved.</exception>
    public async Task ApplyAsync(IReadOnlyList<TopicChunk> chunks, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var chunk in chunks)
        {
            var generation = await MovePositionAsync(chunk.Topic, chunk.Start, chunk.Next, ct)
                ?? throw new PositionMovedException(chunk.Topic);
            await using var batch = Batch(transaction);
            if (chunk.Topic == UseCaseTopics.UseCases)
            {
                foreach (var useCaseEvent in chunk.Events.Cast<UseCaseEvent>())
                    AddUseCase(batch, useCaseEvent, generation);
            }
            else if (GraphTopics.TryParseCurrent(chunk.Topic, out var useCaseId))
            {
                foreach (var state in chunk.Events.Cast<StateEvent>())
                    AddState(batch, useCaseId, state, generation);
            }
            if (batch.BatchCommands.Count > 0)
                await batch.ExecuteNonQueryAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }

    /// <summary>Saves a position past commit markers and aborted messages, which carry no data.</summary>
    /// <exception cref="PositionMovedException">The position moved.</exception>
    public async Task SavePositionAsync(string topic, long from, long to, CancellationToken ct)
    {
        if (await MovePositionAsync(topic, from, to, ct) is null)
            throw new PositionMovedException(topic);
    }

    /// <summary>
    /// The end of a topic read anew: deletes the rows of older generations and ends the rebuild. Returns
    /// false and keeps everything if the topic held no message while rows exist: an empty topic never
    /// replaces data (e.g. after the broker lost its data, until the writer publishes again).
    /// </summary>
    public async Task<bool> FinishRebuildAsync(string topic, bool messagesRead, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var generation = await db.OwnCheckpoints.Where(c => c.Topic == topic).Select(c => c.Generation).FirstAsync(ct);
        if (topic == UseCaseTopics.UseCases)
        {
            if (!messagesRead && await db.OwnUseCases.AnyAsync(ct))
                return false;
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM own_use_case WHERE generation < {generation}", ct);
        }
        else if (GraphTopics.TryParseCurrent(topic, out var useCaseId))
        {
            if (!messagesRead && (await db.OwnNodes.AnyAsync(n => n.UseCaseId == useCaseId, ct)
                || await db.OwnRelations.AnyAsync(r => r.UseCaseId == useCaseId, ct)))
                return false;
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM own_node WHERE use_case_id = {useCaseId} AND generation < {generation}", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM own_relation WHERE use_case_id = {useCaseId} AND generation < {generation}", ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM own_batch WHERE use_case_id = {useCaseId} AND generation < {generation}", ct);
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE own_checkpoint SET rebuilding = FALSE, updated_at = now() WHERE topic = {topic}", ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    /// <summary>Moves the saved position from <paramref name="from"/> to <paramref name="to"/>; returns the generation, or null if it was not at <paramref name="from"/>.</summary>
    private async Task<long?> MovePositionAsync(string topic, long from, long to, CancellationToken ct) =>
        (await db.Database.SqlQuery<long>($"""
            UPDATE own_checkpoint SET next_offset = {to}, updated_at = now()
            WHERE topic = {topic} AND next_offset = {from}
            RETURNING generation AS "Value"
            """).ToListAsync(ct)) is [var generation] ? generation : null;

    private NpgsqlBatch Batch(IDbContextTransaction transaction) =>
        new((NpgsqlConnection)db.Database.GetDbConnection(), (NpgsqlTransaction)transaction.GetDbTransaction());

    /// <summary>An upsert by key, or a delete for a tombstone. A deleted use case takes its graph rows and position along.</summary>
    private static void AddUseCase(NpgsqlBatch batch, UseCaseEvent useCaseEvent, long generation)
    {
        switch (useCaseEvent)
        {
            case UseCaseUpserted upserted:
                Add(batch, """
                    INSERT INTO own_use_case (use_case_id, name, generation) VALUES ($1, $2, $3)
                    ON CONFLICT (use_case_id) DO UPDATE SET name = EXCLUDED.name, generation = EXCLUDED.generation
                    """, upserted.UseCaseId, upserted.Name, generation);
                break;
            case UseCaseDeleted deleted:
                foreach (var table in new[] { "own_use_case", "own_node", "own_relation", "own_batch" })
                    Add(batch, $"DELETE FROM {table} WHERE use_case_id = $1", deleted.UseCaseId);
                Add(batch, "DELETE FROM own_checkpoint WHERE topic = $1", GraphTopics.Current(deleted.UseCaseId));
                break;
        }
    }

    /// <summary>An upsert by key, or a delete for a tombstone; the message is the full state of its key.</summary>
    private static void AddState(NpgsqlBatch batch, Guid useCaseId, StateEvent state, long generation)
    {
        switch (state)
        {
            case NodeState node:
                Add(batch, """
                    INSERT INTO own_node (use_case_id, node_id, classification, status, version, property_values, caused_by, updated_at, generation)
                    VALUES ($1, $2, $3, $4, $5, $6, $7, now(), $8)
                    ON CONFLICT (use_case_id, node_id) DO UPDATE SET classification = EXCLUDED.classification,
                        status = EXCLUDED.status, version = EXCLUDED.version, property_values = EXCLUDED.property_values,
                        caused_by = EXCLUDED.caused_by, updated_at = EXCLUDED.updated_at, generation = EXCLUDED.generation
                    """, useCaseId, node.NodeId, node.Classification, node.Status, node.Version,
                    new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = JsonSerializer.Serialize(node.Values) },
                    node.CausedBy, generation);
                break;
            case RelationState relation:
                Add(batch, """
                    INSERT INTO own_relation (use_case_id, subject, predicate, object, generation) VALUES ($1, $2, $3, $4, $5)
                    ON CONFLICT (use_case_id, subject, predicate, object) DO UPDATE SET generation = EXCLUDED.generation
                    """, useCaseId, relation.Subject, relation.Predicate, relation.Object, generation);
                break;
            case BatchApplied applied:
                Add(batch, """
                    INSERT INTO own_batch (use_case_id, batch_id, nodes, relations, conflicts, generation) VALUES ($1, $2, $3, $4, $5, $6)
                    ON CONFLICT (use_case_id, batch_id) DO UPDATE SET nodes = EXCLUDED.nodes, relations = EXCLUDED.relations,
                        conflicts = EXCLUDED.conflicts, generation = EXCLUDED.generation
                    """, useCaseId, applied.BatchId, applied.Nodes, applied.Relations, applied.Conflicts, generation);
                break;
            case NodeStateDeleted deleted:
                Add(batch, "DELETE FROM own_node WHERE use_case_id = $1 AND node_id = $2", useCaseId, deleted.NodeId);
                break;
            case RelationStateDeleted deleted:
                Add(batch, "DELETE FROM own_relation WHERE use_case_id = $1 AND subject = $2 AND predicate = $3 AND object = $4",
                    useCaseId, deleted.Subject, deleted.Predicate, deleted.Object);
                break;
            case BatchAppliedDeleted deleted:
                Add(batch, "DELETE FROM own_batch WHERE use_case_id = $1 AND batch_id = $2", useCaseId, deleted.BatchId);
                break;
        }
    }

    private static void Add(NpgsqlBatch batch, string sql, params object[] values)
    {
        var command = new NpgsqlBatchCommand(sql);
        foreach (var value in values)
            command.Parameters.Add(value as NpgsqlParameter ?? new NpgsqlParameter { Value = value });
        batch.BatchCommands.Add(command);
    }
}
