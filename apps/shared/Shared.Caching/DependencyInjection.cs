using Microsoft.Extensions.DependencyInjection;

namespace Shared.Caching;

public static class DependencyInjection
{
    /// <summary>Registers a Redis-backed <c>IDistributedCache</c> plus the typed <see cref="ICacheStore"/>.</summary>
    public static IServiceCollection AddRedisCaching(
        this IServiceCollection services, string connectionString, string? instanceName = null)
    {
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            if (!string.IsNullOrWhiteSpace(instanceName)) options.InstanceName = instanceName;
        });

        services.AddSingleton<ICacheStore, RedisCacheStore>();
        return services;
    }
}
