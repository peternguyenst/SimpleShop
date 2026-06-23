namespace Shared.Messaging;

/// <summary>
/// Publishes an integration event. The application calls this and is unaware of HOW the event is
/// persisted/dispatched. With the Postgres outbox wired (<c>AddPostgresOutbox</c>), a SaveChanges
/// interceptor transparently writes published events to the outbox in the SAME transaction as the
/// domain change — so there is no dual-write and the use case never touches an outbox.
/// </summary>
public interface IIntegrationEventPublisher
{
    void Publish(IntegrationEvent evt);
}

/// <summary>
/// Scoped buffer of events published during the current unit of work; drained by the outbox interceptor
/// when the DbContext saves. (Registered by <c>AddPostgresOutbox</c>.)
/// </summary>
public sealed class IntegrationEventBuffer : IIntegrationEventPublisher
{
    private readonly List<IntegrationEvent> _events = [];

    public void Publish(IntegrationEvent evt) => _events.Add(evt);

    public IReadOnlyList<IntegrationEvent> Drain()
    {
        if (_events.Count == 0) return [];
        var copy = _events.ToArray();
        _events.Clear();
        return copy;
    }
}
