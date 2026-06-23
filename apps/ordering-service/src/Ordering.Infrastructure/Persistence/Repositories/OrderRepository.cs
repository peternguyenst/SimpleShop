using Microsoft.EntityFrameworkCore;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Domain.Entities;

namespace Ordering.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(OrderingDbContext db) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default) =>
        db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, ct);

    public async Task<IReadOnlyList<Order>> ListByUserAsync(string userId, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync(ct);

    public async Task AddAsync(Order order, CancellationToken ct = default) =>
        await db.Orders.AddAsync(order, ct);
}
