using Inventory.Application.Contracts.Abstractions;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Wires EF Core (Postgres), repositories and the unit of work. The inbox/dedup store is registered
    /// transparently by <c>AddPostgresInboxConsumer</c> in the Worker (Shared.Messaging.Postgres).
    /// </summary>
    public static IServiceCollection AddInventoryInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Read the connection string lazily from DI configuration so host/test overrides are honoured.
        services.AddDbContext<InventoryDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("InventoryDb")
                ?? throw new InvalidOperationException("Connection string 'InventoryDb' is not configured.")));

        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
