using Basket.Application.Contracts.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Caching;

namespace Basket.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real Basket.Api pipeline against a Testcontainers Redis, with auth swapped for
/// <see cref="TestAuthHandler"/> and the catalog gateway swapped for <see cref="StubCatalogGateway"/>
/// (so no live catalog-service is needed). The basket store is the real Redis-backed repository.
/// </summary>
public sealed class BasketApiFactory(string redisConnectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = redisConnectionString,
                // A base address is required to wire Catalog.Sdk's typed client even though the gateway is stubbed.
                ["Services:Catalog:BaseAddress"] = "http://catalog.invalid",
            }));

        builder.ConfigureTestServices(services =>
        {
            // Swap the real Catalog.Sdk-backed gateway for an in-process stub (ConfigureTestServices runs last).
            services.RemoveAll<ICatalogGateway>();
            services.AddSingleton<ICatalogGateway, StubCatalogGateway>();

            // The in-memory ConnectionStrings:Redis override isn't reliably applied before
            // AddBasketInfrastructure reads it (WebApplicationFactory + minimal-hosting ordering), so the
            // app falls back to the appsettings default (localhost:6379) and times out. Re-point the Redis
            // cache at the test container here, where ConfigureTestServices runs last (matches catalog's DbContext override).
            services.RemoveAll<ICacheStore>();
            services.RemoveAll<IDistributedCache>();
            services.AddRedisCaching(redisConnectionString, instanceName: "basket:");

            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            // Make the Test scheme the default so [Authorize] resolves to it instead of the real
            // GatewayHeaders scheme registered by AddPlatformAuth().
            services.Configure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                o.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}
