using Basket.Application.Contracts.Abstractions;
using Basket.Domain.Entities;
using Shared.Caching;

namespace Basket.Infrastructure.Persistence;

/// <summary>
/// <see cref="IBasketRepository"/> over <c>ICacheStore</c> (Redis). The basket is the primary store
/// here, not a cache, so entries are written without a TTL. Keyed by the caller's user id.
/// </summary>
public sealed class RedisBasketRepository(ICacheStore cache) : IBasketRepository
{
    private static string KeyFor(string userId) => $"basket:{userId}";

    public async Task<CustomerBasket?> GetAsync(string userId, CancellationToken ct = default)
    {
        var record = await cache.GetAsync<BasketRecord>(KeyFor(userId), ct);
        return record?.ToDomain();
    }

    public Task SaveAsync(CustomerBasket basket, CancellationToken ct = default) =>
        cache.SetAsync(KeyFor(basket.UserId), BasketRecord.FromDomain(basket), ttl: null, ct);

    public Task DeleteAsync(string userId, CancellationToken ct = default) =>
        cache.RemoveAsync(KeyFor(userId), ct);
}
