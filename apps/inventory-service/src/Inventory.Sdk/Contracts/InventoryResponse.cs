namespace Inventory.Sdk.Contracts;

/// <summary>Published wire contract: available stock for one size of a product.</summary>
public record StockLevelResponse(string Size, int Available);

/// <summary>Published wire contract for a product's stock across sizes. Consumers deserialize into this.</summary>
public record InventoryResponse(Guid ProductId, IReadOnlyCollection<StockLevelResponse> Stocks);

/// <summary>Request body for the admin adjust endpoint (productId is in the route).</summary>
public record AdjustStockRequest(string Size, int Delta);
