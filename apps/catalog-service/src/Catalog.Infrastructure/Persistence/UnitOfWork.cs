using Catalog.Application.Contracts.Abstractions;

namespace Catalog.Infrastructure.Persistence;

public sealed class UnitOfWork(CatalogDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
