namespace Basket.Application.Contracts.Abstractions;

/// <summary>
/// Read boundary onto catalog-service for the add-item flow: resolve a product's name + price.
/// Use cases depend on this; the Infrastructure implementation calls <c>Catalog.Sdk</c>. Returns
/// null when the product does not exist (→ 404 on add).
/// </summary>
public interface ICatalogGateway
{
    Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default);
}

/// <summary>Minimal catalog read model the basket needs to snapshot a line.</summary>
public record CatalogProduct(Guid Id, string Name, decimal Price, string Currency);
