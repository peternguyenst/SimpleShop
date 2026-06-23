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
/// <para><see cref="IOutboxStore"/> (dispatcher side) is used by the OutboxDispatcher in Ordering.Worker:
/// it claims unsent rows with FOR UPDATE SKIP LOCKED, publishes them, and marks them sent in one
/// transaction — concurrency-safe across multiple worker replicas.</para>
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
    // Claims a batch with FOR UPDATE SKIP LOCKED inside one transaction, publishes each row, marks it sent,
    // and commits. Concurrent dispatchers skip each other's locked rows, so Ordering.Worker is safe at ANY
    // replica count (the lock is held across the publish; batches are small + the poll interval is short).
    public async Task<int> ProcessPendingAsync(
        int batchSize, Func<OutboxMessage, CancellationToken, Task> publishAsync, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var pending = await db.OutboxMessages
            .FromSqlInterpolated(
                $@"SELECT * FROM outbox_messages
                   WHERE ""ProcessedAt"" IS NULL
                   ORDER BY ""OccurredAt""
                   LIMIT {batchSize}
                   FOR UPDATE SKIP LOCKED")
            .ToListAsync(ct);

        foreach (var msg in pending)
        {
            await publishAsync(msg, ct);
            msg.ProcessedAt = DateTimeOffset.UtcNow;
        }

        if (pending.Count > 0) await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return pending.Count;
    }
}
