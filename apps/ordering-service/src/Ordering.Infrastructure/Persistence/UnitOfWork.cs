using Microsoft.EntityFrameworkCore;
using Npgsql;
using Ordering.Application.Contracts.Abstractions;
using Shared.Kernel;

namespace Ordering.Infrastructure.Persistence;

public sealed class UnitOfWork(OrderingDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Surface a unique-constraint race (e.g. two concurrent checkouts with the same Idempotency-Key)
            // as a domain ConflictException; the use case turns it into an idempotent replay.
            throw new ConflictException("A concurrent operation violated a uniqueness constraint.");
        }
    }
}
