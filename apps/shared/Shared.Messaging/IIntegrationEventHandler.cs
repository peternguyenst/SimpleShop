namespace Shared.Messaging;

/// <summary>Handles a consumed integration event. Implemented in a consuming service (e.g. inventory).</summary>
public interface IIntegrationEventHandler<in TEvent> where TEvent : IntegrationEvent
{
    Task HandleAsync(TEvent evt, CancellationToken ct);
}
