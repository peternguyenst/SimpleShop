namespace Shared.Messaging;

/// <summary>
/// Strategy for processing a consumed event. The Kafka consumer delegates to this so cross-cutting
/// concerns (e.g. transactional inbox dedup) live OUTSIDE the consume loop and OUTSIDE the handler —
/// the application handler only implements the effect.
/// </summary>
public interface IMessageProcessor<in TEvent> where TEvent : IntegrationEvent
{
    Task ProcessAsync(TEvent evt, CancellationToken ct);
}
