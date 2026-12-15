// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Text;
using System.Text.Json;
using Gaeco.Boilerplate.Api.Platform;
using Gaeco.Boilerplate.Api.Writing;
using Confluent.Kafka;
using Gaeco.Graph.Contracts;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Gaeco.Boilerplate.Api.Tests.Writing;

public class GraphWriterTests
{
    private static readonly KafkaSettings Kafka = new("broker:29092", "http://keycloak/token", "app-boilerplate", "secret");
    private static readonly Guid UseCase = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly IProducer<string, byte[]> _producer = Substitute.For<IProducer<string, byte[]>>();
    private readonly List<(string Topic, Message<string, byte[]> Message)> _sent = [];
    private ProducerConfig? _config;

    private GraphWriter Writer()
    {
        _producer.When(p => p.Produce(Arg.Any<string>(), Arg.Any<Message<string, byte[]>>(), Arg.Any<Action<DeliveryReport<string, byte[]>>>()))
            .Do(call => _sent.Add((call.ArgAt<string>(0), call.ArgAt<Message<string, byte[]>>(1))));
        return new GraphWriter(Kafka, NullLogger<GraphWriter>.Instance, config =>
        {
            _config = config;
            return _producer;
        });
    }

    private static string Header(Message<string, byte[]> message, string name) =>
        Encoding.UTF8.GetString(message.Headers.GetLastBytes(name));

    private static NodeUpserted Note(string nodeId) => new()
    {
        UseCaseId = UseCase,
        NodeId = nodeId,
        Classification = "https://example.org/test#Thing",
        Values = new Dictionary<string, string?> { ["https://example.org/test#name"] = nodeId },
    };

    [Fact]
    public async Task A_change_is_one_transaction_into_the_own_inbox()
    {
        var writer = Writer();

        var changeId = await writer.SendChangeAsync(Note("n1"), TestContext.Current.CancellationToken);

        _config!.TransactionalId.ShouldBe("app-boilerplate.writer");
        _config.AllowAutoCreateTopics.ShouldBe(false);
        _config.SaslOauthbearerScope.ShouldBe("kafka");
        _producer.Received(1).InitTransactions(Arg.Any<TimeSpan>());
        _producer.Received(1).BeginTransaction();
        _producer.Received(1).CommitTransaction(Arg.Any<TimeSpan>());
        var (topic, message) = _sent.ShouldHaveSingleItem();
        topic.ShouldBe("ekkodale.gaeco.graph.inbox.app-boilerplate");
        message.Key.ShouldBe("app-boilerplate");
        Header(message, "ce_type").ShouldBe("NodeUpserted");
        Header(message, "ce_source").ShouldBe("app-boilerplate");
        Header(message, "ce_id").ShouldBe(changeId);
        Header(message, "content-type").ShouldBe("application/json");
        using var body = JsonDocument.Parse(message.Value);
        body.RootElement.GetProperty("NodeId").GetString().ShouldBe("n1");
        body.RootElement.TryGetProperty("BatchId", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task A_snapshot_ends_with_BatchCompleted_under_one_batch_id_and_source()
    {
        var writer = Writer();

        var batchId = await writer.SendSnapshotAsync(UseCase, "samples", [Note("n1"), Note("n2")], TestContext.Current.CancellationToken);

        _producer.Received(1).BeginTransaction();
        _producer.Received(1).CommitTransaction(Arg.Any<TimeSpan>());
        _sent.Select(s => Header(s.Message, "ce_type")).ShouldBe(["NodeUpserted", "NodeUpserted", "BatchCompleted"]);
        foreach (var (_, message) in _sent)
        {
            message.Key.ShouldBe("samples");
            using var body = JsonDocument.Parse(message.Value);
            body.RootElement.GetProperty("BatchId").GetString().ShouldBe(batchId);
            body.RootElement.GetProperty("Source").GetString().ShouldBe("samples");
        }
    }

    [Fact]
    public async Task A_change_batch_says_so_in_BatchCompleted()
    {
        var writer = Writer();

        await writer.SendChangeBatchAsync(UseCase, null, [Note("n1"), Note("n2")], TestContext.Current.CancellationToken);

        _producer.Received(1).CommitTransaction(Arg.Any<TimeSpan>());
        var (_, last) = _sent[^1];
        using var body = JsonDocument.Parse(last.Value);
        body.RootElement.GetProperty("Mode").GetString().ShouldBe(BatchMode.Changes);
        last.Key.ShouldBe("app-boilerplate");
    }

    [Fact]
    public async Task A_failed_produce_aborts_the_transaction()
    {
        var writer = Writer();
        _producer.When(p => p.Produce(Arg.Any<string>(), Arg.Any<Message<string, byte[]>>(), Arg.Any<Action<DeliveryReport<string, byte[]>>>()))
            .Do(_ => throw new ProduceException<string, byte[]>(new Error(ErrorCode.MsgSizeTooLarge), new DeliveryResult<string, byte[]>()));

        await Should.ThrowAsync<ProduceException<string, byte[]>>(() => writer.SendChangeAsync(Note("n1"), TestContext.Current.CancellationToken));

        _producer.Received(1).AbortTransaction(Arg.Any<TimeSpan>());
        _producer.DidNotReceive().CommitTransaction(Arg.Any<TimeSpan>());
    }
}
