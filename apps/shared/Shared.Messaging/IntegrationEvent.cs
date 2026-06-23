namespace Shared.Messaging;

/// <summary>Base envelope for integration events published to / consumed from the bus.</summary>
public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Logical event name (defaults to the concrete type name). Serialized for routing/inspection.</summary>
    public string EventType => GetType().Name;
}
