using Shared.Messaging;

namespace Ordering.UnitTests.Doubles;

/// <summary>In-memory IIntegrationEventPublisher — records published events so tests can assert OrderPlaced.</summary>
public sealed class FakeEventPublisher : IIntegrationEventPublisher
{
    public List<IntegrationEvent> Published { get; } = new();

    public void Publish(IntegrationEvent evt) => Published.Add(evt);
}
