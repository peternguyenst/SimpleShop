using Inventory.Application.Contracts.Abstractions;
using Inventory.Domain.Entities;

namespace Inventory.UnitTests.Doubles;

/// <summary>In-memory stand-in for IStockRepository + IUnitOfWork — lets use cases be tested without EF/Postgres.</summary>
public sealed class FakeStockRepository : IStockRepository, IUnitOfWork
{
    public List<StockItem> Items { get; } = new();
    public int SaveChangesCallCount { get; private set; }

    public Task<IReadOnlyList<StockItem>> GetByProductAsync(Guid productId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockItem>>(
            Items.Where(s => s.ProductId == productId).OrderBy(s => s.Size).ToList());

    public Task<IReadOnlyList<StockItem>> GetByProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockItem>>(
            Items.Where(s => productIds.Contains(s.ProductId)).OrderBy(s => s.ProductId).ThenBy(s => s.Size).ToList());

    public Task<StockItem?> GetBySkuAsync(Guid productId, string size, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(s => s.ProductId == productId && s.Size == size));

    public Task AddAsync(StockItem item, CancellationToken ct = default)
    {
        Items.Add(item);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }
}
