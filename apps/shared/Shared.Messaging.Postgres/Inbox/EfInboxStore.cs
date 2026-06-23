using Microsoft.EntityFrameworkCore;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

/// <summary>
/// Consumer-side dedup store over any <typeparamref name="TContext"/>. <see cref="MarkProcessedAsync"/>
/// only stages the row — the <see cref="TransactionalInboxProcessor{TEvent,TContext}"/> commits it in the
/// SAME transaction as the handler's effect, so "apply effect + record eventId" is one DB transaction.
/// </summary>
public sealed class EfInboxStore<TContext>(TContext db) : IInboxStore
    where TContext : DbContext
{
    public Task<bool> HasProcessedAsync(Guid eventId, CancellationToken ct = default) =>
        db.Set<InboxMessage>().AsNoTracking().AnyAsync(m => m.EventId == eventId, ct);

    public async Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default)
    {
        if (db.Set<InboxMessage>().Local.Any(m => m.EventId == eventId)) return;
        await db.Set<InboxMessage>().AddAsync(new InboxMessage { EventId = eventId }, ct);
    }
}
