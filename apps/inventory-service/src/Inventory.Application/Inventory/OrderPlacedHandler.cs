using Inventory.Application.Contracts.Abstractions;
using Microsoft.Extensions.Logging;
using Shared.Messaging;

namespace Inventory.Application.Inventory;

/// <summary>
/// Consumes <see cref="OrderPlacedEvent"/> and decrements stock per ordered line. Idempotent by
/// <c>eventId</c> (an event may be redelivered — at-least-once): if the inbox has already seen the id we
/// skip; otherwise we decrement every line AND record the id, committed in ONE transaction
/// (see docs/messaging.md). <c>Handler</c>/<c>HandleAsync</c> is the message-bus consumer naming convention.
/// </summary>
public sealed class OrderPlacedHandler(
    IInboxStore inbox,
    IStockRepository stock,
    IUnitOfWork uow,
    ILogger<OrderPlacedHandler> logger) : IIntegrationEventHandler<OrderPlacedEvent>
{
    public async Task HandleAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        if (await inbox.HasProcessedAsync(evt.EventId, ct))
        {
            logger.LogInformation("Skipping already-processed OrderPlaced {EventId}", evt.EventId);
            return;
        }

        foreach (var line in evt.Lines)
        {
            var item = await stock.GetBySkuAsync(line.ProductId, line.Size, ct);
            if (item is null)
            {
                // Never stocked this SKU — nothing to decrement. Still record the event so it isn't reprocessed.
                logger.LogWarning(
                    "OrderPlaced {EventId}: no stock row for product {ProductId} size {Size}; skipping line",
                    evt.EventId, line.ProductId, line.Size);
                continue;
            }

            item.Decrement(line.Quantity);
        }

        // Record the eventId in the same unit of work as the decrements -> one DB transaction.
        await inbox.MarkProcessedAsync(evt.EventId, ct);
        await uow.SaveChangesAsync(ct);

        logger.LogInformation("Applied OrderPlaced {EventId} ({LineCount} lines)", evt.EventId, evt.Lines.Count);
    }
}
