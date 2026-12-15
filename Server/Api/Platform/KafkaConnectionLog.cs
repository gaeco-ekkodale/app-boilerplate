// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

using System.Text.RegularExpressions;
using Confluent.Kafka;

namespace Gaeco.Boilerplate.Api.Platform;

/// <summary>
/// Logs the state of a Kafka client's connection, not each librdkafka event: once when every broker
/// is unreachable, once when the broker answers again, and each other error once until its message
/// changes.
/// </summary>
internal sealed partial class KafkaConnectionLog(ILogger logger, string client)
{
    /// <summary>The log facilities of connection attempts and of errors the error handler gets as well.</summary>
    private static readonly HashSet<string> ConnectionFacilities = new(StringComparer.Ordinal) { "FAIL", "ERROR", "OIDC" };

    private readonly Lock _lock = new();

    /// <summary>1 while the client has lost every broker.</summary>
    private int _unreachable;

    /// <summary>The last error logged, without its numbers; null again once the broker is reached.</summary>
    private string? _lastError;

    /// <summary>The error handler (<c>SetErrorHandler</c>) of the client.</summary>
    public void OnError(IClient _, Error error)
    {
        if (error.IsFatal)
        {
            logger.LogError("Kafka client {Client} failed fatally: {Reason} ({Code}).", client, error.Reason, error.Code);
            return;
        }
        if (error.Code == ErrorCode.Local_AllBrokersDown)
        {
            if (Interlocked.Exchange(ref _unreachable, 1) == 0)
                logger.LogWarning("Kafka is unreachable for {Client}: {Reason}. librdkafka reconnects by itself.", client, error.Reason);
            return;
        }
        if (error.Code is ErrorCode.Local_Transport or ErrorCode.Local_Resolve or ErrorCode.Local_TimedOut
            or ErrorCode.NetworkException or ErrorCode.BrokerNotAvailable)
        {
            logger.LogDebug("Kafka client {Client}: {Reason} ({Code}).", client, error.Reason, error.Code);
            return;
        }

        var key = $"{(int)error.Code}:{Numbers().Replace(error.Reason, "#")}";
        lock (_lock)
        {
            if (key == _lastError)
                return;
            _lastError = key;
        }
        var denied = error.Code is ErrorCode.Local_Authentication or ErrorCode.SaslAuthenticationFailed
            or ErrorCode.TopicAuthorizationFailed or ErrorCode.ClusterAuthorizationFailed
            or ErrorCode.TransactionalIdAuthorizationFailed;
        logger.Log(denied ? LogLevel.Error : LogLevel.Warning, "Kafka client {Client}: {Reason} ({Code}).", client, error.Reason, error.Code);
    }

    /// <summary>The log handler (<c>SetLogHandler</c>) of the client.</summary>
    public void OnLog(IClient _, LogMessage message)
    {
        var level = ConnectionFacilities.Contains(message.Facility) ? LogLevel.Debug : message.Level switch
        {
            SyslogLevel.Emergency or SyslogLevel.Alert or SyslogLevel.Critical or SyslogLevel.Error => LogLevel.Error,
            SyslogLevel.Warning => LogLevel.Warning,
            SyslogLevel.Notice => LogLevel.Information,
            _ => LogLevel.Debug,
        };
        if (logger.IsEnabled(level))
            logger.Log(level, "librdkafka {Client} {Facility}: {Message}", client, message.Facility, message.Message);
    }

    /// <summary>The broker answered, e.g. with a committed transaction.</summary>
    public void Reachable()
    {
        if (Volatile.Read(ref _unreachable) == 0 || Interlocked.Exchange(ref _unreachable, 0) == 0)
            return;
        lock (_lock)
            _lastError = null;
        logger.LogInformation("{Client} reaches Kafka again.", client);
    }

    /// <summary>Numbers in a reason, e.g. a duration or an address, which change from one attempt to the next.</summary>
    [GeneratedRegex("[0-9]+")]
    private static partial Regex Numbers();
}
