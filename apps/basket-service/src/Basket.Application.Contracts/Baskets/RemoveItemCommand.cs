namespace Basket.Application.Contracts.Baskets;

/// <summary>Remove a (productId, size) line from the caller's basket.</summary>
public record RemoveItemCommand(
    string UserId,
    Guid ProductId,
    string Size);
