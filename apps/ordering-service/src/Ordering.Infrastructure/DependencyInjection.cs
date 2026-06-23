using Basket.Sdk;
using Catalog.Sdk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Infrastructure.Gateways;
using Ordering.Infrastructure.Persistence;
using Ordering.Infrastructure.Persistence.Repositories;
using Shared.Messaging.Postgres;

namespace Ordering.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Wires EF Core (Postgres), repositories, the unit of work and the outbox (over the DbContext).
    /// Shared by the Api (full) and the Worker (persistence + outbox) composition roots.
    /// </summary>
    public static IServiceCollection AddOrderingPersistence(this IServiceCollection services, IConfiguration config)
    {
        // Transparent transactional outbox: publish buffer + interceptor + dispatcher store (Shared.Messaging.Postgres).
        services.AddPostgresOutbox<OrderingDbContext>();

        // Read the connection string lazily from DI configuration so host/test overrides are honoured.
        // The OutboxInterceptor drains published events into outbox rows in the same SaveChanges.
        services.AddDbContext<OrderingDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("OrderingDb")
                    ?? throw new InvalidOperationException("Connection string 'OrderingDb' is not configured."))
                .AddInterceptors(sp.GetRequiredService<OutboxInterceptor>()));

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    /// <summary>
    /// Registers the cross-service gateways backed by the sibling typed clients (Catalog.Sdk, Basket.Sdk).
    /// Only the Api needs these (checkout); the Worker does not call out to other services.
    /// </summary>
    public static IServiceCollection AddOrderingGateways(this IServiceCollection services, IConfiguration config)
    {
        var catalogBaseAddress = config["Services:Catalog:BaseAddress"]
            ?? throw new InvalidOperationException("'Services:Catalog:BaseAddress' is not configured.");
        var basketBaseAddress = config["Services:Basket:BaseAddress"]
            ?? throw new InvalidOperationException("'Services:Basket:BaseAddress' is not configured.");

        services.AddCatalogClient(catalogBaseAddress);
        services.AddBasketClient(basketBaseAddress);

        services.AddScoped<ICatalogGateway, CatalogGateway>();
        services.AddScoped<IBasketGateway, BasketGateway>();

        return services;
    }
}
