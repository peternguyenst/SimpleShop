using Catalog.Application.Contracts.Abstractions;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Wires EF Core (Postgres), repositories and the unit of work.</summary>
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Read the connection string lazily from DI configuration (not eagerly here) so a host/test
        // override (WebApplicationFactory) is honoured without re-registering the DbContext.
        services.AddDbContext<CatalogDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("CatalogDb")
                ?? throw new InvalidOperationException("Connection string 'CatalogDb' is not configured.")));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
