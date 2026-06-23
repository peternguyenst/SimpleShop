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
