using Microsoft.EntityFrameworkCore;
using Shared.Messaging;

namespace Inventory.Infrastructure.Messaging;

/// <summary>
/// EF-backed consumer-side dedup store over <c>inbox_messages</c>. <see cref="MarkProcessedAsync"/> only
/// stages the row in the change tracker — the handler commits it in the SAME unit of work as the stock
/// decrements, so "apply effect + record eventId" is one DB transaction (docs/messaging.md). The insert
/// is idempotent: if the id is already tracked/known we don't stage a duplicate.
/// </summary>
public sealed class InboxStore(Persistence.InventoryDbContext db) : IInboxStore
{
    public Task<bool> HasProcessedAsync(Guid eventId, CancellationToken ct = default) =>
        db.InboxMessages.AsNoTracking().AnyAsync(m => m.EventId == eventId, ct);

    public async Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default)
    {
        if (db.InboxMessages.Local.Any(m => m.EventId == eventId)) return;
        if (await db.InboxMessages.AnyAsync(m => m.EventId == eventId, ct)) return;

        await db.InboxMessages.AddAsync(new InboxMessage { EventId = eventId }, ct);
    }
}
