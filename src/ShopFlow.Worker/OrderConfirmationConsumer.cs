using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using ShopFlow.Contracts;

namespace ShopFlow.Worker;

/// <summary>
/// Consumes "order.placed" events and sends the order confirmation e-mail (logged to the console).
/// <list type="bullet">
/// <item>Manual ack: a message is removed from the queue only after it was handled.</item>
/// <item>A message that cannot be handled (bad JSON) is rejected without requeue and goes to the dead-letter queue.</item>
/// <item>Delivery is at-least-once, so the same event can arrive twice; for an e-mail that is acceptable here
/// (a real system would remember handled MessageIds).</item>
/// </list>
/// </summary>
internal sealed partial class OrderConfirmationConsumer(
    IOptions<WorkerRabbitMqOptions> options,
    ILogger<OrderConfirmationConsumer> logger) : BackgroundService
{
    public const string QueueName = "shopflow.order-confirmation";
    public const string DeadLetterQueueName = "shopflow.order-confirmation.dead-letter";

    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    private readonly WorkerRabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // RabbitMQ may start after the worker (docker compose); keep trying instead of crashing.
        IConnection? connection = null;
        while (connection is null && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                connection = await CreateConnectionFactory().CreateConnectionAsync(stoppingToken);
            }
            catch (BrokerUnreachableException ex)
            {
                LogBrokerUnreachable(logger, ex, ReconnectDelay.TotalSeconds);
                await Task.Delay(ReconnectDelay, stoppingToken);
            }
        }

        if (connection is null)
        {
            return;
        }

        await using (connection)
        {
            await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
            await DeclareTopologyAsync(channel, stoppingToken);
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _options.PrefetchCount, global: false, stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += (_, delivery) => HandleAsync(channel, delivery, stoppingToken);
            await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer, stoppingToken);
            LogListening(logger, QueueName);

            // The client's automatic recovery reconnects after network problems; just wait for shutdown.
            await Task.Delay(Timeout.Infinite, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        OrderPlaced? order;
        try
        {
            order = JsonSerializer.Deserialize<OrderPlaced>(delivery.Body.Span, JsonSerializerOptions.Web);
        }
        catch (JsonException ex)
        {
            LogInvalidMessage(logger, ex, delivery.BasicProperties.MessageId);
            order = null;
        }

        if (order is null)
        {
            // requeue: false → the queue's dead-letter exchange receives it for inspection.
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken);
            return;
        }

        var email = OrderConfirmationEmail.From(order);
        LogEmail(logger, email.To, email.Subject, email.Body);

        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
    }

    private static async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            MessagingTopology.EventsExchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(
            MessagingTopology.DeadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(DeadLetterQueueName, MessagingTopology.DeadLetterExchange, routingKey: string.Empty, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = MessagingTopology.DeadLetterExchange },
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(QueueName, MessagingTopology.EventsExchange, OrderPlaced.RoutingKey, cancellationToken: cancellationToken);
    }

    private ConnectionFactory CreateConnectionFactory() =>
        new()
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            ClientProvidedName = "shopflow-worker",
        };

    [LoggerMessage(Level = LogLevel.Information, Message = "Listening on queue {Queue}")]
    private static partial void LogListening(ILogger logger, string queue);

    [LoggerMessage(Level = LogLevel.Warning, Message = "RabbitMQ is not reachable yet; retrying in {Seconds} s")]
    private static partial void LogBrokerUnreachable(ILogger logger, Exception exception, double seconds);

    [LoggerMessage(Level = LogLevel.Error, Message = "Message {MessageId} is not a valid OrderPlaced event; sent to the dead-letter queue")]
    private static partial void LogInvalidMessage(ILogger logger, Exception exception, string? messageId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Sending e-mail to {To}: {Subject}\n{Body}")]
    private static partial void LogEmail(ILogger logger, string to, string subject, string body);
}
