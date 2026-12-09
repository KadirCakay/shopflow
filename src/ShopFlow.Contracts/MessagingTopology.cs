namespace ShopFlow.Contracts;

/// <summary>RabbitMQ names shared by publishers and consumers. Declaring them is idempotent, so both sides may do it.</summary>
public static class MessagingTopology
{
    /// <summary>Topic exchange for all integration events; the routing key is the event name ("order.placed").</summary>
    public const string EventsExchange = "shopflow.events";

    /// <summary>Messages a consumer rejects end up here instead of being lost or retried forever.</summary>
    public const string DeadLetterExchange = "shopflow.events.dead-letter";
}
