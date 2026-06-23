using Basket.Application.Contracts.Abstractions;

namespace Basket.IntegrationTests.Infrastructure;

/// <summary>
/// Stand-in for the real <see cref="ICatalogGateway"/> (which calls catalog-service via Catalog.Sdk) so
/// the basket integration tests exercise the HTTP pipeline + Redis without a live catalog-service.
/// Seeds one known product; everything else resolves to null (→ 404 on add).
/// </summary>
public sealed class StubCatalogGateway : ICatalogGateway
{
    public static readonly Guid KnownProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default) =>
        Task.FromResult(productId == KnownProductId
            ? new CatalogProduct(KnownProductId, "Classic Cotton Tee", 19.90m, "USD")
            : null);
}
