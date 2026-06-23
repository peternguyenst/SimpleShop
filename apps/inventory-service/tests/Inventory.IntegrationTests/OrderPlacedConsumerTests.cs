using Inventory.Application.Contracts.Abstractions;
using Inventory.Application.Inventory;
using Inventory.Domain.Entities;
using Inventory.Infrastructure;
using Inventory.Infrastructure.Persistence;
using Inventory.IntegrationTests.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Messaging;
using Shared.Messaging.Postgres;

namespace Inventory.IntegrationTests;

/// <summary>
/// Consumer-level integration test (docs/testing.md): drive the real transparent <b>transactional inbox
/// processor</b> (Shared.Messaging.Postgres) wrapping the real <see cref="OrderPlacedHandler"/> over a real
/// Postgres (Testcontainers, migrated by the fixture). Asserts the EFFECT (stock decremented) and
/// IDEMPOTENCY (re-deliver the same eventId → no double effect, the inbox dedups). The handler itself is
/// unaware of the inbox — we exercise it exactly as the consumer loop does, via IMessageProcessor.
/// </summary>
public sealed class OrderPlacedConsumerTests(InventoryApiFixture fixture) : IClassFixture<InventoryApiFixture>
{
    private ServiceProvider BuildConsumerProvider()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:InventoryDb"] = fixture.ConnectionString,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddInventoryInfrastructure(config);
        // The Worker's wiring: registers the handler + the transactional-inbox processor over InventoryDbContext.
        services.AddPostgresInboxConsumer<OrderPlacedEvent, OrderPlacedHandler, InventoryDbContext>(
            topic: "threadly.order-placed", group: "inventory-service", brokers: "localhost:9092");
        return services.BuildServiceProvider();
    }

    private static OrderPlacedEvent Event(Guid productId, string size, int qty, Guid? eventId = null) => new()
    {
        EventId = eventId ?? Guid.NewGuid(),
        OrderId = Guid.NewGuid(),
        UserId = "user-1",
        Lines = [new OrderPlacedLine { ProductId = productId, Size = size, Quantity = qty }],
    };

    private static async Task SeedStock(IServiceProvider sp, Guid productId, string size, int available)
    {
        using var scope = sp.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IStockRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await repo.AddAsync(StockItem.Create(productId, size, available));
        await uow.SaveChangesAsync();
    }

    private static async Task<int> AvailableFor(IServiceProvider sp, Guid productId, string size)
    {
        using var scope = sp.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IStockRepository>();
        var item = await repo.GetBySkuAsync(productId, size);
        return item!.Available;
    }

    // Each delivery runs in its own scope/DbContext, exactly like the real consumer loop.
    private static async Task Deliver(IServiceProvider sp, OrderPlacedEvent evt)
    {
        using var scope = sp.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<IMessageProcessor<OrderPlacedEvent>>();
        await processor.ProcessAsync(evt, default);
    }

    [Fact]
    public async Task Consuming_order_placed_decrements_stock()
    {
        await using var sp = BuildConsumerProvider();
        var pid = Guid.NewGuid();
        await SeedStock(sp, pid, "M", 10);

        await Deliver(sp, Event(pid, "M", 3));

        Assert.Equal(7, await AvailableFor(sp, pid, "M"));
    }

    [Fact]
    public async Task Redelivering_same_event_does_not_double_decrement()
    {
        await using var sp = BuildConsumerProvider();
        var pid = Guid.NewGuid();
        await SeedStock(sp, pid, "L", 10);
        var evt = Event(pid, "L", 4);

        await Deliver(sp, evt);
        await Deliver(sp, evt); // redelivery of the SAME eventId -> inbox dedups

        Assert.Equal(6, await AvailableFor(sp, pid, "L"));
    }
}
