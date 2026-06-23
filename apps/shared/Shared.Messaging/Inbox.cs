namespace Shared.Messaging;

/// <summary>Records a processed event id for consumer-side dedup (exactly-once effect).</summary>
public sealed class InboxMessage
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Consumer-side dedup store. Implemented in the consuming service's Infrastructure (EF).</summary>
public interface IInboxStore
{
    Task<bool> HasProcessedAsync(Guid eventId, CancellationToken ct = default);
    Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default);
}
