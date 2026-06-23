using Ordering.Application.Contracts.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class UnitOfWork(OrderingDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
