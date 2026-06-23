using Inventory.Domain.Entities;

namespace Inventory.Application.Contracts.Abstractions;

/// <summary>
/// Persistence boundary for <see cref="StockItem"/>. Use cases depend on this, NEVER on the DbContext.
/// Implemented in the Infrastructure layer.
/// </summary>
public interface IStockRepository
{
    /// <summary>All stock rows for one product (one per size).</summary>
    Task<IReadOnlyList<StockItem>> GetByProductAsync(Guid productId, CancellationToken ct = default);

    /// <summary>Stock rows for several products at once (for the batched read endpoint).</summary>
    Task<IReadOnlyList<StockItem>> GetByProductsAsync(IReadOnlyCollection<Guid> productIds, CancellationToken ct = default);

    /// <summary>A single SKU = (productId, size), or null if it has never been stocked.</summary>
    Task<StockItem?> GetBySkuAsync(Guid productId, string size, CancellationToken ct = default);

    Task AddAsync(StockItem item, CancellationToken ct = default);
}
