using Inventory.Application.Contracts.Abstractions;
using Microsoft.Extensions.Logging;
using Shared.Messaging;

namespace Inventory.Application.Inventory;

/// <summary>
/// Consumes <see cref="OrderPlacedEvent"/> and decrements stock per ordered line. The handler ONLY applies
/// the effect (mutating tracked entities) — it does NOT dedup or save. Inbox dedup and the commit are done
/// transparently by Shared.Messaging.Postgres' transactional inbox processor, which wraps this handler so
/// "apply effect + record eventId" is exactly-once in one transaction (see docs/messaging.md).
/// <c>Handler</c>/<c>HandleAsync</c> is the message-bus consumer naming convention.
/// </summary>
public sealed class OrderPlacedHandler(
    IStockRepository stock,
    ILogger<OrderPlacedHandler> logger) : IIntegrationEventHandler<OrderPlacedEvent>
{
    public async Task HandleAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        foreach (var line in evt.Lines)
        {
            var item = await stock.GetBySkuAsync(line.ProductId, line.Size, ct);
            if (item is null)
            {
                // Never stocked this SKU — nothing to decrement; the processor still records the inbox row.
                logger.LogWarning(
                    "OrderPlaced {EventId}: no stock row for product {ProductId} size {Size}; skipping line",
                    evt.EventId, line.ProductId, line.Size);
                continue;
            }

            item.Decrement(line.Quantity);
        }

        logger.LogInformation("Applied OrderPlaced {EventId} ({LineCount} lines)", evt.EventId, evt.Lines.Count);
    }
}
