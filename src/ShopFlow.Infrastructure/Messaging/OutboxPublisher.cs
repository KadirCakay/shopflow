using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using ShopFlow.Contracts;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Messaging;

/// <summary>
/// Background service that moves events from the outbox table to RabbitMQ.
/// <list type="bullet">
/// <item>Rows are locked with <c>FOR UPDATE SKIP LOCKED</c>, so several API instances never publish the same row at once.</item>
/// <item>A row is marked processed only after the broker confirmed it (publisher confirms).</item>
/// <item>If the broker is down the rows stay and are retried on the next tick: at-least-once delivery.</item>
/// </list>
/// </summary>
internal sealed partial class OutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IOptions<RabbitMqOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxPublisher> logger) : BackgroundService, IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.OutboxPollInterval, timeProvider);
        do
        {
            try
            {
                while (await PublishBatchAsync(stoppingToken) == _options.OutboxBatchSize)
                {
                    // A full batch means more may be waiting; continue without waiting for the timer.
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogBatchFailed(logger, ex);
                await ResetChannelAsync();
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <returns>The number of rows handled in this batch.</returns>
    internal async Task<int> PublishBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var messages = await db.OutboxMessages
            .FromSql($"""
                SELECT * FROM outbox_messages
                WHERE processed_at IS NULL
                ORDER BY occurred_at
                LIMIT {_options.OutboxBatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return 0;
        }

        var channel = await GetChannelAsync(cancellationToken);
        foreach (var message in messages)
        {
            try
            {
                var properties = new BasicProperties
                {
                    MessageId = message.Id.ToString(),
                    Type = message.RoutingKey,
                    ContentType = "application/json",
                    DeliveryMode = DeliveryModes.Persistent, // survives a broker restart (queues are durable)
                    Timestamp = new AmqpTimestamp(new DateTimeOffset(message.OccurredAt).ToUnixTimeSeconds()),
                };

                // With publisher confirmation tracking this await completes when the broker has the message,
                // and throws if the broker rejects it.
                await channel.BasicPublishAsync(
                    MessagingTopology.EventsExchange,
                    message.RoutingKey,
                    mandatory: false,
                    properties,
                    Encoding.UTF8.GetBytes(message.Payload),
                    cancellationToken);

                message.MarkPublished(timeProvider.GetUtcNow().UtcDateTime);
                LogPublished(logger, message.RoutingKey, message.Id);
            }
            catch (Exception ex) when (ex is PublishException or AlreadyClosedException or BrokerUnreachableException)
            {
                message.MarkFailed(ex.Message);
                LogPublishFailed(logger, ex, message.Id);
                await ResetChannelAsync();
                break; // the broker is in trouble; keep the rest for the next tick
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages.Count;
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        if (_connection is not { IsOpen: true })
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                ClientProvidedName = "shopflow-api-outbox",
            };
            _connection = await factory.CreateConnectionAsync(cancellationToken);
        }

        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        await _channel.ExchangeDeclareAsync(
            MessagingTopology.EventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        return _channel;
    }

    private async Task ResetChannelAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ResetChannelAsync();
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        Dispose();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Published {RoutingKey} event {MessageId}")]
    private static partial void LogPublished(ILogger logger, string routingKey, Guid messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing outbox message {MessageId} failed; it will be retried")]
    private static partial void LogPublishFailed(ILogger logger, Exception exception, Guid messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox batch failed (is RabbitMQ reachable?); retrying on the next tick")]
    private static partial void LogBatchFailed(ILogger logger, Exception exception);
}
