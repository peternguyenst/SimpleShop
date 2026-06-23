using Basket.Application.Contracts.Abstractions;

namespace Basket.UnitTests.Doubles;

/// <summary>In-memory stand-in for ICatalogGateway — returns seeded products, null for unknown ids.</summary>
public sealed class FakeCatalogGateway : ICatalogGateway
{
    private readonly Dictionary<Guid, CatalogProduct> _products = new();

    public CatalogProduct Add(string name = "Tee", decimal price = 19.90m, string currency = "USD")
    {
        var product = new CatalogProduct(Guid.NewGuid(), name, price, currency);
        _products[product.Id] = product;
        return product;
    }

    public Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default) =>
        Task.FromResult(_products.TryGetValue(productId, out var p) ? p : null);
}
