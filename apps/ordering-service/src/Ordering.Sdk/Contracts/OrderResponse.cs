namespace Ordering.Sdk.Contracts;

/// <summary>Published wire contract for an order. Consumers deserialize ordering responses into this.</summary>
public record OrderResponse(
    Guid Id,
    string UserId,
    string Status,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Total);

public record OrderLineResponse(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
