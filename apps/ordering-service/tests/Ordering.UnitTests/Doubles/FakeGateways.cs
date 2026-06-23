using Ordering.Application.Contracts.Abstractions;

namespace Ordering.UnitTests.Doubles;

/// <summary>In-memory basket gateway — returns a configured snapshot and records the clear call.</summary>
public sealed class FakeBasketGateway : IBasketGateway
{
    public BasketSnapshot? Basket { get; set; }
    public int ClearCallCount { get; private set; }

    public Task<BasketSnapshot?> GetBasketAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult(Basket);

    public Task ClearBasketAsync(string userId, CancellationToken ct = default)
    {
        ClearCallCount++;
        return Task.CompletedTask;
    }
}

/// <summary>In-memory catalog gateway — resolves products from a configured dictionary.</summary>
public sealed class FakeCatalogGateway : ICatalogGateway
{
    public Dictionary<Guid, CatalogProduct> Products { get; } = new();

    public Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default) =>
        Task.FromResult(Products.TryGetValue(productId, out var p) ? p : null);
}
