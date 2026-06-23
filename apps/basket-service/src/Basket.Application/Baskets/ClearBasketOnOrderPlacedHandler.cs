using Basket.Application.Contracts.Abstractions;
using Microsoft.Extensions.Logging;
using Shared.Messaging;

namespace Basket.Application.Baskets;

/// <summary>
/// Consumes <see cref="OrderPlacedEvent"/> and clears the buyer's basket. This is the RELIABLE clear — the
/// synchronous clear in ordering's checkout is only a fast path, so a failed sync clear self-heals here.
/// Idempotent by nature (deleting a missing key is a no-op), so no inbox/dedup is needed despite
/// at-least-once delivery. <c>Handler</c>/<c>HandleAsync</c> is the message-bus consumer naming convention.
/// </summary>
public sealed class ClearBasketOnOrderPlacedHandler(
    IBasketRepository baskets,
    ILogger<ClearBasketOnOrderPlacedHandler> logger) : IIntegrationEventHandler<OrderPlacedEvent>
{
    public async Task HandleAsync(OrderPlacedEvent evt, CancellationToken ct)
    {
        await baskets.DeleteAsync(evt.UserId, ct);
        logger.LogInformation("Cleared basket for {UserId} after order {OrderId}", evt.UserId, evt.OrderId);
    }
}
