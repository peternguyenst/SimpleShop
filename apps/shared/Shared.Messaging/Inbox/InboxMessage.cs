namespace Shared.Messaging;

/// <summary>Records a processed event id for consumer-side dedup (exactly-once effect).</summary>
public sealed class InboxMessage
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}
