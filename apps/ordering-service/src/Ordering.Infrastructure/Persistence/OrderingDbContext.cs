using Microsoft.EntityFrameworkCore;
using Ordering.Domain.Entities;
using Shared.Kernel.Persistence;
using Shared.Messaging;

namespace Ordering.Infrastructure.Persistence;

public class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Transactional outbox rows (Shared.Messaging entity). Written in the checkout transaction.</summary>
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Guarantee no unbounded string columns: every string defaults to a bounded length.
        // Per-property HasMaxLength(...) in entity configurations overrides this.
        configurationBuilder.Properties<string>().HaveMaxLength(StringLengths.Medium);
        base.ConfigureConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingDbContext).Assembly);
        // The outbox table mapping lives in Shared.Messaging.Postgres (not this assembly) -> apply explicitly.
        modelBuilder.ApplyConfiguration(new Shared.Messaging.Postgres.OutboxMessageConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
