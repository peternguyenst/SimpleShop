using Ordering.Application.Contracts.Abstractions;

namespace Ordering.IntegrationTests.Infrastructure;

/// <summary>
/// In-memory basket gateway for integration tests, so checkout can run end-to-end through the real
/// HTTP pipeline + real Postgres without a live basket-service. Pre-seeded with the test user's basket.
/// </summary>
public sealed class StubBasketGateway : IBasketGateway
{
    public static readonly Guid SeededProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public int ClearCallCount { get; private set; }

    public Task<BasketSnapshot?> GetBasketAsync(string userId, CancellationToken ct = default)
    {
        // Anyone with a basket gets a single tee; "empty-user" gets an empty basket.
        if (userId == "empty-user")
            return Task.FromResult<BasketSnapshot?>(new BasketSnapshot(userId, Array.Empty<BasketLineSnapshot>()));

        var snapshot = new BasketSnapshot(userId, new[]
        {
            new BasketLineSnapshot(SeededProductId, "Classic Cotton Tee", "M", 19.90m, "USD", 2),
        });
        return Task.FromResult<BasketSnapshot?>(snapshot);
    }

    public Task ClearBasketAsync(string userId, CancellationToken ct = default)
    {
        ClearCallCount++;
        return Task.CompletedTask;
    }
}

/// <summary>In-memory catalog gateway: knows the one seeded product the stub basket references.</summary>
public sealed class StubCatalogGateway : ICatalogGateway
{
    public Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken ct = default)
    {
        if (productId != StubBasketGateway.SeededProductId)
            return Task.FromResult<CatalogProduct?>(null);

        return Task.FromResult<CatalogProduct?>(
            new CatalogProduct(productId, "Classic Cotton Tee", new[] { "S", "M", "L" }));
    }
}
