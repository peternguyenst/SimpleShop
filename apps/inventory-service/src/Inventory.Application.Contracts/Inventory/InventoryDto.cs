using Inventory.Domain.Entities;

namespace Inventory.Application.Contracts.Inventory;

/// <summary>Available stock for a single size of a product.</summary>
public record StockLevelDto(string Size, int Available);

/// <summary>Internal read model: a product's stock across its sizes. Mapped from domain entities.</summary>
public record InventoryDto(Guid ProductId, IReadOnlyCollection<StockLevelDto> Stocks)
{
    public static InventoryDto FromDomain(Guid productId, IEnumerable<StockItem> items) =>
        new(productId, items
            .OrderBy(s => s.Size)
            .Select(s => new StockLevelDto(s.Size, s.Available))
            .ToList());
}
