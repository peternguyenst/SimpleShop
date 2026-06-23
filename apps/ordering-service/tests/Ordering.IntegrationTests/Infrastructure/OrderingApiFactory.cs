using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Infrastructure.Persistence;

namespace Ordering.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real Ordering.Api pipeline against a Testcontainers Postgres, with auth swapped for
/// <see cref="TestAuthHandler"/> and the cross-service gateways swapped for in-memory stubs (so
/// checkout runs end-to-end without live catalog/basket). Ordering's Program migrates on startup when
/// MigrateOnStartup=true, so the real schema (orders, order_lines, outbox_messages) lands in the container.
/// </summary>
public sealed class OrderingApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderingDb"] = connectionString,
                ["MigrateOnStartup"] = "true",
                // AddOrderingGateways requires these at startup; the typed clients are never actually
                // called because the gateways are replaced below.
                ["Services:Catalog:BaseAddress"] = "http://catalog.invalid",
                ["Services:Basket:BaseAddress"] = "http://basket.invalid",
            }));

        builder.ConfigureTestServices(services =>
        {
            // No DbContext re-registration: the service reads ConnectionStrings:OrderingDb lazily, so the
            // override above points the real DbContext at the Testcontainers Postgres.

            // Swap the SDK-backed gateways for in-memory stubs (legitimate isolation of external services).
            services.RemoveAll<IBasketGateway>();
            services.RemoveAll<ICatalogGateway>();
            services.AddSingleton<IBasketGateway, StubBasketGateway>();
            services.AddSingleton<ICatalogGateway, StubCatalogGateway>();

            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            services.Configure<AuthenticationOptions>(o =>
            {
                o.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                o.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                o.DefaultScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}
