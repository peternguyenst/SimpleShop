using Shared.Messaging;

namespace Ordering.UnitTests.Doubles;

/// <summary>In-memory IOutbox — records enqueued events so tests can assert the OrderPlaced dual-write.</summary>
public sealed class FakeOutbox : IOutbox
{
    public List<IntegrationEvent> Enqueued { get; } = new();

    public Task EnqueueAsync(IntegrationEvent evt, CancellationToken ct = default)
    {
        Enqueued.Add(evt);
        return Task.CompletedTask;
    }
}
