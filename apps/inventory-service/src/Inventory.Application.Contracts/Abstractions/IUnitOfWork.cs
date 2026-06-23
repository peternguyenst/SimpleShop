namespace Inventory.Application.Contracts.Abstractions;

/// <summary>Commits a unit of work. Hides the DbContext's SaveChanges from use cases.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
