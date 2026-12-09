namespace ShopFlow.Infrastructure.Messaging;

/// <summary>An integration event waiting to be published (a row of outbox_messages).</summary>
public sealed class OutboxMessage
{
    public const int RoutingKeyMaxLength = 100;
    public const int LastErrorMaxLength = 2000;

    private OutboxMessage()
    {
    }

    public OutboxMessage(string routingKey, string payload, DateTime occurredAtUtc)
    {
        RoutingKey = routingKey;
        Payload = payload;
        OccurredAt = occurredAtUtc;
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public string RoutingKey { get; private set; } = null!;

    /// <summary>The event as JSON (a jsonb column).</summary>
    public string Payload { get; private set; } = null!;

    public DateTime OccurredAt { get; private set; }

    /// <summary>Null until the broker confirmed the message.</summary>
    public DateTime? ProcessedAt { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public void MarkPublished(DateTime utcNow)
    {
        ProcessedAt = utcNow;
        Attempts++;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length <= LastErrorMaxLength ? error : error[..LastErrorMaxLength];
    }
}
