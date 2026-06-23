using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ordering.Infrastructure.Persistence;

/// <summary>Applies migrations on startup (dev) / via an init Job (cluster). Ordering has no seed data.</summary>
public static class OrderingDbMigrator
{
    public static async Task MigrateAsync(OrderingDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);
        logger.LogInformation("Ordering database migrated.");
    }
}
