namespace Inventory.Application.Contracts.Inventory;

/// <summary>Admin stock adjustment for one SKU. <paramref name="Delta"/> may be negative.</summary>
public record AdjustStockCommand(Guid ProductId, string Size, int Delta);
