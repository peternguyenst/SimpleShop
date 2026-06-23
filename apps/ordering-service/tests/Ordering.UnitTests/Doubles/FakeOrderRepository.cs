using Ordering.Application.Contracts.Abstractions;
using Ordering.Domain.Entities;

namespace Ordering.UnitTests.Doubles;

/// <summary>In-memory stand-in for IOrderRepository + IUnitOfWork — lets use cases be tested without EF/Postgres.</summary>
public sealed class FakeOrderRepository : IOrderRepository, IUnitOfWork
{
    public List<Order> Items { get; } = new();
    public int SaveChangesCallCount { get; private set; }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(o => o.Id == id));

    public Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default) =>
        Task.FromResult(Items.FirstOrDefault(o => o.IdempotencyKey == idempotencyKey));

    public Task<IReadOnlyList<Order>> ListByUserAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Order>>(
            Items.Where(o => o.UserId == userId).OrderByDescending(o => o.PlacedAt).ToList());

    public Task AddAsync(Order order, CancellationToken ct = default)
    {
        Items.Add(order);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }
}
