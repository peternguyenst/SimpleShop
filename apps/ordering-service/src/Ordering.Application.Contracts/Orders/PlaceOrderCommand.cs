namespace Ordering.Application.Contracts.Orders;

/// <summary>
/// Checkout takes no HTTP body — the user is the token's <c>sub</c> and the basket is fetched
/// via Basket.Sdk. The controller supplies the resolved <paramref name="UserId"/> and the
/// client-provided <paramref name="IdempotencyKey"/> (the <c>Idempotency-Key</c> header) so a
/// retried/double-submitted checkout returns the original order instead of creating a duplicate.
/// </summary>
public record PlaceOrderCommand(string UserId, string IdempotencyKey);

/// <summary>Result of checkout: the order, and whether it was newly created (201) or an idempotent replay (200).</summary>
public record PlaceOrderResult(OrderDto Order, bool Created);
