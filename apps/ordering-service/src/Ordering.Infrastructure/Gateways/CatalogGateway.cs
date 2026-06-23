using Catalog.Sdk;
using Ordering.Application.Contracts.Abstractions;

namespace Ordering.Infrastructure.Gateways;

/// <summary>
/// Adapter from the ordering port <see cref="ICatalogGateway"/> to the typed <see cref="CatalogClient"/>
/// (Catalog.Sdk). This is the only place ordering touches catalog's wire contract — use cases stay
/// free of the SDK types.
/// </summary>
public sealed class CatalogGateway(CatalogClient client) : ICatalogGateway
{
    public async Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await client.GetProductAsync(productId, ct);
        return product is null
            ? null
            : new CatalogProduct(product.Id, product.Name, product.Sizes);
    }
}
