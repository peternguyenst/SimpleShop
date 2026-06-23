using Basket.Application.Contracts.Abstractions;
using Basket.Infrastructure.Catalog;
using Basket.Infrastructure.Persistence;
using Catalog.Sdk;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Caching;

namespace Basket.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Redis-backed basket store (via <c>Shared.Caching</c>) + the basket repository. Needed by BOTH the Api
    /// and the Worker (the OrderPlaced consumer clears baskets), so it's split from the catalog gateway.
    /// </summary>
    public static IServiceCollection AddBasketPersistence(this IServiceCollection services, IConfiguration config)
    {
        // Connection string read lazily from DI configuration so host/test overrides are honoured
        // without re-registering the cache against a real container.
        services.AddRedisCaching(config, connectionStringName: "Redis", instanceName: "basket:");
        services.AddScoped<IBasketRepository, RedisBasketRepository>();
        return services;
    }

    /// <summary>
    /// The catalog gateway (via <c>Catalog.Sdk</c>'s typed client). Only the Api needs it (price/name lookup
    /// on add-item); the Worker does not call catalog.
    /// </summary>
    public static IServiceCollection AddBasketGateways(this IServiceCollection services, IConfiguration config)
    {
        var catalogBaseAddress = config["Services:Catalog:BaseAddress"]
            ?? throw new InvalidOperationException("'Services:Catalog:BaseAddress' is not configured.");
        services.AddCatalogClient(catalogBaseAddress);
        services.AddScoped<ICatalogGateway, CatalogGateway>();
        return services;
    }
}
