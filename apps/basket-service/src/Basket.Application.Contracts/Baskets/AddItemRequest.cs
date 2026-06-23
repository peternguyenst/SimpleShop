namespace Basket.Application.Contracts.Baskets;

/// <summary>Request body for adding/incrementing a basket line (per the API contract).</summary>
public record AddItemRequest(Guid ProductId, string Size, int Quantity);
