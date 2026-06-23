using Microsoft.EntityFrameworkCore;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

/// <summary>
/// Dispatcher-side outbox store over any <typeparamref name="TContext"/>. Claims a batch with
/// <c>FOR UPDATE SKIP LOCKED</c> in one transaction, publishes each row, marks it sent, and commits —
/// concurrency-safe across multiple dispatcher replicas. (The columns are named by
/// <see cref="OutboxMessageConfiguration"/>: table <c>outbox_messages</c>, PascalCase columns.)
/// </summary>
public sealed class EfOutboxStore<TContext>(TContext db) : IOutboxStore
    where TContext : DbContext
{
    public async Task<int> ProcessPendingAsync(
        int batchSize, Func<OutboxMessage, CancellationToken, Task> publishAsync, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var pending = await db.Set<OutboxMessage>()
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
