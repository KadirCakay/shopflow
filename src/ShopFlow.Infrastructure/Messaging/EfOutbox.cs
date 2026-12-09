using System.Text.Json;
using ShopFlow.Application.Common.Interfaces;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Messaging;

/// <summary>Adds the event to the scoped DbContext; the caller's next SaveChanges commits it with the business change.</summary>
internal sealed class EfOutbox(AppDbContext db, TimeProvider timeProvider) : IOutbox
{
    public void Add<TEvent>(string routingKey, TEvent integrationEvent)
        where TEvent : class
    {
        var payload = JsonSerializer.Serialize(integrationEvent, JsonSerializerOptions.Web);
        db.OutboxMessages.Add(new OutboxMessage(routingKey, payload, timeProvider.GetUtcNow().UtcDateTime));
    }
}
