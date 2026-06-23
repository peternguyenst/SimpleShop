using Basket.Domain.Entities;

namespace Basket.Application.Contracts.Abstractions;

/// <summary>
/// Persistence boundary for <see cref="CustomerBasket"/>. Use cases depend on this, NEVER on the
/// cache/Redis client directly. Implemented in the Infrastructure layer over <c>ICacheStore</c>.
/// </summary>
public interface IBasketRepository
{
    Task<CustomerBasket?> GetAsync(string userId, CancellationToken ct = default);
    Task SaveAsync(CustomerBasket basket, CancellationToken ct = default);
    Task DeleteAsync(string userId, CancellationToken ct = default);
}
