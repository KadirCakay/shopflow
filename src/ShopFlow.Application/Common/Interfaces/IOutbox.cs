namespace ShopFlow.Application.Common.Interfaces;

/// <summary>
/// Transactional outbox. <see cref="Add"/> stores an integration event in the same database
/// transaction as the business change (the next SaveChanges commits both or neither).
/// A background publisher sends stored events to the message broker afterwards.
/// <para>
/// Publishing directly after commit would lose the event if the broker were down at that moment
/// (or the process crashed in between): the "dual write" problem.
/// </para>
/// </summary>
public interface IOutbox
{
    void Add<TEvent>(string routingKey, TEvent integrationEvent)
        where TEvent : class;
}
