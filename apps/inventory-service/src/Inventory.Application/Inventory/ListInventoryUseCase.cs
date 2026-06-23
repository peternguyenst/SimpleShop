using Inventory.Application.Contracts.Abstractions;
using Inventory.Application.Contracts.Inventory;

namespace Inventory.Application.Inventory;

/// <summary>Query use case: stock for several products at once (batched read). Skips products with no stock rows.</summary>
public sealed class ListInventoryUseCase(IStockRepository stock)
{
    public async Task<IReadOnlyList<InventoryDto>> ExecuteAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0) return [];

        var items = await stock.GetByProductsAsync(productIds, ct);
        return items
            .GroupBy(s => s.ProductId)
            .Select(g => InventoryDto.FromDomain(g.Key, g))
            .OrderBy(dto => dto.ProductId)
            .ToList();
    }
}
