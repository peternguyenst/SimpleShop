using Microsoft.EntityFrameworkCore;
using Shared.Messaging;

namespace Shared.Messaging.Postgres;

/// <summary>
/// Transparent transactional inbox. Per message: open a transaction, skip if the <c>eventId</c> was already
/// processed, otherwise invoke the handler (which only mutates tracked entities — it does NOT save), record
/// the <c>eventId</c>, then SaveChanges + commit. So "apply effect + dedup" is exactly-once and the
/// application handler is unaware of the inbox. Handler + this processor share the scoped DbContext.
/// </summary>
internal sealed class TransactionalInboxProcessor<TEvent, TContext>(
    TContext db,
    IInboxStore inbox,
    IIntegrationEventHandler<TEvent> handler) : IMessageProcessor<TEvent>
    where TEvent : IntegrationEvent
    where TContext : DbContext
{
    public async Task ProcessAsync(TEvent evt, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (await inbox.HasProcessedAsync(evt.EventId, ct))
        {
            await tx.CommitAsync(ct);   // already applied — at-least-once redelivery, no-op
            return;
        }

        await handler.HandleAsync(evt, ct);          // mutates tracked entities; must NOT save
        await inbox.MarkProcessedAsync(evt.EventId, ct);
        await db.SaveChangesAsync(ct);               // effect + inbox row in one transaction
        await tx.CommitAsync(ct);
    }
}
