using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Shared.Caching;

public static class DependencyInjection
{
    /// <summary>Registers a Redis-backed <c>IDistributedCache</c> + the typed <see cref="ICacheStore"/> from a literal connection string.</summary>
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

    /// <summary>
    /// Same, but the connection string is read <b>lazily</b> from the DI <see cref="IConfiguration"/> when the options
    /// are built — so a host/test configuration override (e.g. <c>WebApplicationFactory</c>) is honoured. Prefer this
    /// in services so integration tests can point at a real container without re-registering the cache.
    /// </summary>
    public static IServiceCollection AddRedisCaching(
        this IServiceCollection services, IConfiguration config, string connectionStringName = "Redis", string? instanceName = null)
    {
        services.AddStackExchangeRedisCache(options =>
        {
            if (!string.IsNullOrWhiteSpace(instanceName)) options.InstanceName = instanceName;
        });

        services.AddOptions<RedisCacheOptions>().Configure<IConfiguration>((options, cfg) =>
            options.Configuration = cfg.GetConnectionString(connectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{connectionStringName}' is not configured."));

        services.AddSingleton<ICacheStore, RedisCacheStore>();
        return services;
    }
}
