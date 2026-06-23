using Microsoft.Extensions.DependencyInjection;

namespace Basket.Sdk;

public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="BasketClient"/> as a typed HttpClient with standard resilience
    /// (retries, circuit breaker, timeout). Call from a consuming service's startup.
    /// </summary>
    public static IServiceCollection AddBasketClient(this IServiceCollection services, string baseAddress)
    {
        services.AddHttpClient<BasketClient>(client => client.BaseAddress = new Uri(baseAddress))
            .AddStandardResilienceHandler();
        return services;
    }
}
