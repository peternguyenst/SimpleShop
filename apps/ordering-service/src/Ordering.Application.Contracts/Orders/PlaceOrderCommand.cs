namespace Ordering.Application.Contracts.Orders;

/// <summary>
/// Checkout takes no HTTP body — the user is the token's <c>sub</c> and the basket is fetched
/// via Basket.Sdk. The controller supplies the resolved <paramref name="UserId"/>.
/// </summary>
public record PlaceOrderCommand(string UserId);
