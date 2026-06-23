using Ordering.Domain.Entities;

namespace Ordering.Application.Contracts.Abstractions;

/// <summary>
/// Persistence boundary for <see cref="Order"/>. Use cases depend on this, NEVER on the DbContext.
/// Implemented in the Infrastructure layer.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> ListByUserAsync(string userId, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
}
