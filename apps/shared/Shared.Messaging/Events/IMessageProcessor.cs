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

/// <summary>
/// Default processor: just invoke the handler. Used by consumers that don't need a DB inbox — e.g. the
/// Redis-backed basket clear, which is idempotent by nature.
/// </summary>
internal sealed class DirectMessageProcessor<TEvent>(IIntegrationEventHandler<TEvent> handler)
    : IMessageProcessor<TEvent> where TEvent : IntegrationEvent
{
    public Task ProcessAsync(TEvent evt, CancellationToken ct) => handler.HandleAsync(evt, ct);
}
