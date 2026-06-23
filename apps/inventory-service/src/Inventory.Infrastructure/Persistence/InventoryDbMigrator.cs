using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Persistence;

/// <summary>Applies migrations on startup (dev) / via an init Job in-cluster. Inventory has no seed data.</summary>
public static class InventoryDbMigrator
{
    public static async Task MigrateAsync(InventoryDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);
        logger.LogInformation("Inventory database migrated.");
    }
}
