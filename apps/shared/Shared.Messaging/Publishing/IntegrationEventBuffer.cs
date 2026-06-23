namespace Shared.Messaging;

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
