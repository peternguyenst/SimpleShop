using Inventory.Application.Contracts.Abstractions;
using Inventory.Application.Contracts.Inventory;

namespace Inventory.Application.Inventory;

/// <summary>Query use case: stock levels (per size) for a single product. Null when the product has no stock rows.</summary>
public sealed class GetProductInventoryUseCase(IStockRepository stock)
{
    public async Task<InventoryDto?> ExecuteAsync(Guid productId, CancellationToken ct = default)
    {
        var items = await stock.GetByProductAsync(productId, ct);
        return items.Count == 0 ? null : InventoryDto.FromDomain(productId, items);
    }
}
