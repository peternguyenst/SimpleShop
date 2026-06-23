using Basket.Application.Contracts.Abstractions;
using Basket.Domain.Entities;

namespace Basket.UnitTests.Doubles;

/// <summary>In-memory stand-in for IBasketRepository — lets use cases be tested without Redis.</summary>
public sealed class FakeBasketRepository : IBasketRepository
{
    private readonly Dictionary<string, CustomerBasket> _store = new();

    public int SaveCallCount { get; private set; }
    public int DeleteCallCount { get; private set; }

    public Task<CustomerBasket?> GetAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult(_store.TryGetValue(userId, out var b) ? b : null);

    public Task SaveAsync(CustomerBasket basket, CancellationToken ct = default)
    {
        SaveCallCount++;
        _store[basket.UserId] = basket;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string userId, CancellationToken ct = default)
    {
        DeleteCallCount++;
        _store.Remove(userId);
        return Task.CompletedTask;
    }
}
