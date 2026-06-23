using Shared.Messaging;

namespace Ordering.Application.Orders;

/// <summary>
/// Integration event published on successful checkout (topic <c>threadly.order-placed</c>).
/// The type name IS the wire <c>eventType</c> — Shared.Messaging derives it from <c>GetType().Name</c>,
/// so this record MUST be named <c>OrderPlaced</c> to satisfy the API contract.
/// Payload: { orderId, userId, lines:[{ productId, size, quantity }] } (plus the envelope fields).
/// </summary>
public sealed record OrderPlaced(
    Guid OrderId,
    string UserId,
    IReadOnlyList<OrderPlacedLine> Lines) : IntegrationEvent;

public sealed record OrderPlacedLine(Guid ProductId, string Size, int Quantity);
