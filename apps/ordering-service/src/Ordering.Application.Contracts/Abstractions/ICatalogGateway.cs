namespace Ordering.Application.Contracts.Abstractions;

/// <summary>
/// Port over catalog-service. Cross-service calls go through Catalog.Sdk; the Infrastructure adapter
/// implements this against the typed client so use cases stay free of the SDK's wire types.
/// </summary>
public interface ICatalogGateway
{
    /// <summary>Resolves a product for checkout validation. Returns null when the product does not exist.</summary>
    Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default);
}

/// <summary>The subset of a catalog product ordering needs to validate a basket line.</summary>
public record CatalogProduct(Guid Id, string Name, IReadOnlyCollection<string> Sizes);
