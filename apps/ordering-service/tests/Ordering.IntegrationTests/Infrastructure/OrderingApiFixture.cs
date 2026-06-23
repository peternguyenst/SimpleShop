using Testcontainers.PostgreSql;

namespace Ordering.IntegrationTests.Infrastructure;

/// <summary>
/// Per-test-class fixture: starts one real Postgres container, then hosts the API against it.
/// The container is created once and reused by every test in the class.
/// </summary>
public sealed class OrderingApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public OrderingApiFactory Factory { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        Factory = new OrderingApiFactory(_db.GetConnectionString());
        // Touch a client so the host builds and Program runs its migrations against the container.
        using var _ = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null) await Factory.DisposeAsync();
        await _db.DisposeAsync();
    }
}
