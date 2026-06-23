using Microsoft.Extensions.DependencyInjection;

namespace Ordering.Sdk;

public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="OrderingClient"/> as a typed HttpClient with standard resilience
    /// (retries, circuit breaker, timeout). Call from a consuming service's startup.
    /// </summary>
    public static IServiceCollection AddOrderingClient(this IServiceCollection services, string baseAddress)
    {
        services.AddHttpClient<OrderingClient>(client => client.BaseAddress = new Uri(baseAddress))
            .AddStandardResilienceHandler();
        return services;
    }
}
