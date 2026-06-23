using Shared.Kernel.Persistence;
using Shared.Messaging;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<StockItem> StockItems => Set<StockItem>();

    /// <summary>Consumer-side dedup table (inbox) — records processed integration-event ids.</summary>
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Guarantee no unbounded string columns: every string defaults to a bounded length.
        // Per-property HasMaxLength(...) in entity configurations overrides this.
        configurationBuilder.Properties<string>().HaveMaxLength(StringLengths.Medium);
        base.ConfigureConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
        // The inbox table mapping lives in Shared.Messaging.Postgres (not this assembly) -> apply explicitly.
        modelBuilder.ApplyConfiguration(new Shared.Messaging.Postgres.InboxMessageConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
