namespace Basket.Sdk.Contracts;

/// <summary>Request body for adding/incrementing a basket line (mirrors the API contract).</summary>
public record AddItemRequest(Guid ProductId, string Size, int Quantity);
