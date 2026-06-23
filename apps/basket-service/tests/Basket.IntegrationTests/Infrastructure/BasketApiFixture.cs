using Testcontainers.Redis;

namespace Basket.IntegrationTests.Infrastructure;

/// <summary>
/// Per-test-class fixture: starts one real Redis container, then hosts the API against it.
/// The container is created once and reused by every test in the class.
/// </summary>
public sealed class BasketApiFixture : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine")
        .Build();

    public BasketApiFactory Factory { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _redis.StartAsync();
        Factory = new BasketApiFactory(_redis.GetConnectionString());
        // Touch a client so the host builds.
        using var _ = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null) await Factory.DisposeAsync();
        await _redis.DisposeAsync();
    }
}
