using Catalog.Application.Contracts.Abstractions;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.Doubles;

/// <summary>In-memory stand-in for IProductRepository — lets use cases be tested without EF/Postgres.</summary>
public sealed class FakeProductRepository : IProductRepository, IUnitOfWork
{
    public List<Product> Items { get; } = new();
    public int SaveChangesCallCount { get; private set; }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<Product>> ListAsync(string? category, int skip, int take, CancellationToken ct = default)
    {
        IEnumerable<Product> q = Items;
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(p => p.Category == category);
        return Task.FromResult<IReadOnlyList<Product>>(q.OrderBy(p => p.Name).Skip(skip).Take(take).ToList());
    }

    public Task AddAsync(Product product, CancellationToken ct = default)
    {
        Items.Add(product);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }
}
