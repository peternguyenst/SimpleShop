using Inventory.Application.Contracts.Abstractions;

namespace Inventory.Infrastructure.Persistence;

public sealed class UnitOfWork(InventoryDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
