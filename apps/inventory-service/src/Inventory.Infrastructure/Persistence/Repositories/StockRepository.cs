using Inventory.Application.Contracts.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories;

public sealed class StockRepository(InventoryDbContext db) : IStockRepository
{
    public async Task<IReadOnlyList<StockItem>> GetByProductAsync(Guid productId, CancellationToken ct = default) =>
        await db.StockItems.AsNoTracking()
            .Where(s => s.ProductId == productId)
            .OrderBy(s => s.Size)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<StockItem>> GetByProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default)
    {
        if (productIds.Count == 0) return [];
        return await db.StockItems.AsNoTracking()
            .Where(s => productIds.Contains(s.ProductId))
            .OrderBy(s => s.ProductId).ThenBy(s => s.Size)
            .ToListAsync(ct);
    }

    public Task<StockItem?> GetBySkuAsync(Guid productId, string size, CancellationToken ct = default) =>
        db.StockItems.FirstOrDefaultAsync(s => s.ProductId == productId && s.Size == size, ct);

    public async Task AddAsync(StockItem item, CancellationToken ct = default) =>
        await db.StockItems.AddAsync(item, ct);
}
