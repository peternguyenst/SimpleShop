using Basket.Application.Contracts.Abstractions;
using Catalog.Sdk;

namespace Basket.Infrastructure.Catalog;

/// <summary>
/// <see cref="ICatalogGateway"/> implemented over <c>Catalog.Sdk</c>'s typed client — the only sanctioned
/// way to reach catalog-service (no hand-rolled HttpClient). Maps the SDK contract to the basket's read model.
/// </summary>
public sealed class CatalogGateway(CatalogClient catalog) : ICatalogGateway
{
    public async Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await catalog.GetProductAsync(productId, ct);
        return product is null
            ? null
            : new CatalogProduct(product.Id, product.Name, product.Price, product.Currency);
    }
}
