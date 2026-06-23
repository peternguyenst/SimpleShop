using Catalog.Domain.Entities;

namespace Catalog.Application.Contracts.Abstractions;

/// <summary>
/// Persistence boundary for <see cref="Product"/>. Use cases depend on this, NEVER on the DbContext.
/// Implemented in the Infrastructure layer.
/// </summary>
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> ListAsync(string? category, int skip, int take, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
}
