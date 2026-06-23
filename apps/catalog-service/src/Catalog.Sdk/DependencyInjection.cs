using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Sdk;

public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="CatalogClient"/> as a typed HttpClient with standard resilience
    /// (retries, circuit breaker, timeout). Call from a consuming service's startup.
    /// </summary>
    public static IServiceCollection AddCatalogClient(this IServiceCollection services, string baseAddress)
    {
        services.AddHttpClient<CatalogClient>(client => client.BaseAddress = new Uri(baseAddress))
            .AddStandardResilienceHandler();
        return services;
    }
}
