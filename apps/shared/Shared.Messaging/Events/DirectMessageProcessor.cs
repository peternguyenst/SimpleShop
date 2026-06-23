namespace Shared.Messaging;

/// <summary>
/// Default processor: just invoke the handler. Used by consumers that don't need a DB inbox — e.g. the
/// Redis-backed basket clear, which is idempotent by nature.
/// </summary>
internal sealed class DirectMessageProcessor<TEvent>(IIntegrationEventHandler<TEvent> handler)
    : IMessageProcessor<TEvent> where TEvent : IntegrationEvent
{
    public Task ProcessAsync(TEvent evt, CancellationToken ct) => handler.HandleAsync(evt, ct);
}
