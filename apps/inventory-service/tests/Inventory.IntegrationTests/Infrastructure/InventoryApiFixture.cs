using Testcontainers.PostgreSql;

namespace Inventory.IntegrationTests.Infrastructure;

/// <summary>
/// Per-test-class fixture: starts one real Postgres container, then hosts the API against it.
/// The container is created once and reused by every test in the class.
/// </summary>
public sealed class InventoryApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public InventoryApiFactory Factory { get; private set; } = default!;

    public string ConnectionString => _db.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _db.StartAsync();
        Factory = new InventoryApiFactory(_db.GetConnectionString());
        // Touch a client so the host builds and Program runs its migrate against the container.
        using var _ = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null) await Factory.DisposeAsync();
        await _db.DisposeAsync();
    }
}
