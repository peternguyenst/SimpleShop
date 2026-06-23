namespace Basket.Sdk.Contracts;

/// <summary>Published wire contract for a basket. Consumers deserialize basket responses into this.</summary>
public record BasketResponse(
    string UserId,
    IReadOnlyCollection<BasketItemResponse> Items,
    decimal Total);

public record BasketItemResponse(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    decimal LineTotal);
