using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Sdk;

public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="InventoryClient"/> as a typed HttpClient with standard resilience
    /// (retries, circuit breaker, timeout). Call from a consuming service's startup.
    /// </summary>
    public static IServiceCollection AddInventoryClient(this IServiceCollection services, string baseAddress)
    {
        services.AddHttpClient<InventoryClient>(client => client.BaseAddress = new Uri(baseAddress))
            .AddStandardResilienceHandler();
        return services;
    }
}
