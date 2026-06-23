namespace Inventory.Application.Contracts.Inventory;

/// <summary>Request body for the adjust endpoint (productId comes from the route).</summary>
public record AdjustStockRequest(string Size, int Delta);
