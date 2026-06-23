using Inventory.Application.Contracts.Abstractions;
using Inventory.Application.Inventory;
using Inventory.Domain.Entities;
using Inventory.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shared.Messaging;

namespace Inventory.IntegrationTests;

/// <summary>
/// Consumer-level integration test (docs/testing.md): drive the real <see cref="OrderPlacedHandler"/>
/// over a real Postgres (Testcontainers) using the actual EF-backed repository + inbox store, and assert
/// the EFFECT (stock decremented) and IDEMPOTENCY (re-deliver the same eventId → no double effect).
/// We drive the consumer/handler, not the inbox repo directly.
/// </summary>
public sealed class OrderPlacedConsumerTests(InventoryApiFixture fixture) : IClassFixture<InventoryApiFixture>
{
    private IServiceScope NewScope() => fixture.Factory.Services.CreateScope();

    private static OrderPlacedHandler BuildHandler(IServiceScope scope) => new(
        scope.ServiceProvider.GetRequiredService<IInboxStore>(),
        scope.ServiceProvider.GetRequiredService<IStockRepository>(),
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
        NullLogger<OrderPlacedHandler>.Instance);

    private static OrderPlacedEvent Event(Guid productId, string size, int qty, Guid? eventId = null) => new()
    {
        EventId = eventId ?? Guid.NewGuid(),
        OrderId = Guid.NewGuid(),
        UserId = "user-1",
        Lines = [new OrderPlacedLine { ProductId = productId, Size = size, Quantity = qty }],
    };

    private async Task SeedStock(Guid productId, string size, int available)
    {
        using var scope = NewScope();
        var repo = scope.ServiceProvider.GetRequiredService<IStockRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        await repo.AddAsync(StockItem.Create(productId, size, available));
        await uow.SaveChangesAsync();
    }

    private async Task<int> AvailableFor(Guid productId, string size)
    {
        using var scope = NewScope();
        var repo = scope.ServiceProvider.GetRequiredService<IStockRepository>();
        var item = await repo.GetBySkuAsync(productId, size);
        return item!.Available;
    }

    [Fact]
    public async Task Consuming_order_placed_decrements_stock()
    {
        var pid = Guid.NewGuid();
        await SeedStock(pid, "M", 10);

        using (var scope = NewScope())
            await BuildHandler(scope).HandleAsync(Event(pid, "M", 3), default);

        Assert.Equal(7, await AvailableFor(pid, "M"));
    }

    [Fact]
    public async Task Redelivering_same_event_does_not_double_decrement()
    {
        var pid = Guid.NewGuid();
        await SeedStock(pid, "L", 10);
        var evt = Event(pid, "L", 4);

        // Each delivery runs in its own scope/DbContext, exactly like the real consumer loop.
        using (var scope = NewScope())
            await BuildHandler(scope).HandleAsync(evt, default);
        using (var scope = NewScope())
            await BuildHandler(scope).HandleAsync(evt, default); // redelivery of the SAME eventId

        Assert.Equal(6, await AvailableFor(pid, "L"));
    }
}
