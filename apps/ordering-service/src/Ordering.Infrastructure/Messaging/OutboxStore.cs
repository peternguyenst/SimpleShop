using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ordering.Infrastructure.Persistence;
using Shared.Messaging;

namespace Ordering.Infrastructure.Messaging;

/// <summary>
/// Outbox implemented over <see cref="OrderingDbContext"/>.
///
/// <para><see cref="IOutbox"/> (producer side) is used INSIDE the checkout transaction: it adds an
/// <see cref="OutboxMessage"/> to the same DbContext, so the order rows and the event row commit
/// atomically when the unit of work saves.</para>
///
/// <para><see cref="IOutboxStore"/> (dispatcher side) is used by the OutboxDispatcher in Ordering.Worker
/// to read unsent rows and mark them sent after a successful Kafka publish.</para>
/// </summary>
public sealed class OutboxStore(OrderingDbContext db) : IOutbox, IOutboxStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // ---- producer side (IOutbox) ----
    public async Task EnqueueAsync(IntegrationEvent evt, CancellationToken ct = default)
    {
        var message = new OutboxMessage
        {
            Id = evt.EventId,
            Type = evt.EventType,
            Payload = JsonSerializer.Serialize(evt, evt.GetType(), JsonOptions),
            OccurredAt = evt.OccurredAt,
            ProcessedAt = null,
        };

        // Enlist in the current DbContext; committed by the use case's IUnitOfWork.SaveChangesAsync.
        await db.OutboxMessages.AddAsync(message, ct);
    }

    // ---- dispatcher side (IOutboxStore) ----
    // NOTE: GetPendingAsync does NOT lock rows (no FOR UPDATE SKIP LOCKED). This is safe ONLY because the
    // dispatcher runs at minReplicaCount: 1 (see docs/messaging.md). If Ordering.Worker is ever scaled >1,
    // concurrent dispatchers would double-publish rows — add row-locking first (Kafka is at-least-once and
    // inventory's inbox dedups, so it's not catastrophic, but don't rely on that).
    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken ct = default) =>
        await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(batchSize)
            .ToListAsync(ct);

    public async Task MarkSentAsync(Guid id, CancellationToken ct = default)
    {
        var message = await db.OutboxMessages.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (message is null) return;
        message.ProcessedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
