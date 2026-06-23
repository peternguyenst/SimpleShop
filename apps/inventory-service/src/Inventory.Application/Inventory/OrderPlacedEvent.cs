using Shared.Messaging;

namespace Inventory.Application.Inventory;

/// <summary>
/// Inventory's OWN consumer-side view of the <c>OrderPlaced</c> integration event (topic
/// <c>threadly.order-placed</c>). It mirrors the wire shape published by ordering-service but is defined
/// here on purpose — we do NOT reference ordering's projects across the service boundary.
/// The envelope fields (eventId, occurredAt, type) come from <see cref="IntegrationEvent"/>.
/// </summary>
public sealed record OrderPlacedEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string UserId { get; init; } = default!;
    public IReadOnlyList<OrderPlacedLine> Lines { get; init; } = [];
}

/// <summary>One ordered line: which SKU = (productId, size) and how many to decrement.</summary>
public sealed record OrderPlacedLine
{
    public Guid ProductId { get; init; }
    public string Size { get; init; } = default!;
    public int Quantity { get; init; }
}
