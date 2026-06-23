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
    /// Wires the Redis-backed basket store (via <c>Shared.Caching</c>), the basket repository, and the
    /// catalog gateway (via <c>Catalog.Sdk</c>'s typed client).
    /// </summary>
    public static IServiceCollection AddBasketInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var redis = config.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string 'Redis' is not configured.");

        services.AddRedisCaching(redis, instanceName: "basket:");

        var catalogBaseAddress = config["Services:Catalog:BaseAddress"]
            ?? throw new InvalidOperationException("'Services:Catalog:BaseAddress' is not configured.");
        services.AddCatalogClient(catalogBaseAddress);

        services.AddScoped<IBasketRepository, RedisBasketRepository>();
        services.AddScoped<ICatalogGateway, CatalogGateway>();

        return services;
    }
}
