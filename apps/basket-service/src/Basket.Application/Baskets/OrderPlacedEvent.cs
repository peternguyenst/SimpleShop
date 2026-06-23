using Shared.Messaging;

namespace Basket.Application.Baskets;

/// <summary>
/// Basket's OWN consumer-side view of the <c>OrderPlaced</c> integration event (topic
/// <c>threadly.order-placed</c>). Mirrors the wire shape published by ordering-service but is defined here
/// on purpose — we do NOT reference ordering across the service boundary. Basket only needs the userId.
/// </summary>
public sealed record OrderPlacedEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string UserId { get; init; } = default!;
    public IReadOnlyList<OrderPlacedLine> Lines { get; init; } = [];
}

public sealed record OrderPlacedLine
{
    public Guid ProductId { get; init; }
    public string Size { get; init; } = default!;
    public int Quantity { get; init; }
}
