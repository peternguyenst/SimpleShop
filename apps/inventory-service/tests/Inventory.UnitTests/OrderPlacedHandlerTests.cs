using Inventory.Application.Inventory;
using Inventory.Domain.Entities;
using Inventory.UnitTests.Doubles;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Inventory.UnitTests;

public class OrderPlacedHandlerTests
{
    private static OrderPlacedHandler BuildHandler(FakeStockRepository repo, FakeInboxStore inbox) =>
        new(inbox, repo, repo, NullLogger<OrderPlacedHandler>.Instance);

    private static OrderPlacedEvent Event(Guid eventId, Guid productId, string size, int qty) => new()
    {
        EventId = eventId,
        OrderId = Guid.NewGuid(),
        UserId = "user-1",
        Lines = [new OrderPlacedLine { ProductId = productId, Size = size, Quantity = qty }],
    };

    [Fact]
    public async Task Decrements_stock_and_records_event()
    {
        var repo = new FakeStockRepository();
        var inbox = new FakeInboxStore();
        var pid = Guid.NewGuid();
        repo.Items.Add(StockItem.Create(pid, "M", 10));

        var evt = Event(Guid.NewGuid(), pid, "M", 3);
        await BuildHandler(repo, inbox).HandleAsync(evt, default);

        Assert.Equal(7, repo.Items.Single().Available);
        Assert.Contains(evt.EventId, inbox.Processed);
        Assert.Equal(1, repo.SaveChangesCallCount);
    }

    [Fact]
    public async Task Is_idempotent_on_redelivery()
    {
        var repo = new FakeStockRepository();
        var inbox = new FakeInboxStore();
        var pid = Guid.NewGuid();
        repo.Items.Add(StockItem.Create(pid, "M", 10));
        var handler = BuildHandler(repo, inbox);

        var evt = Event(Guid.NewGuid(), pid, "M", 3);
        await handler.HandleAsync(evt, default);
        await handler.HandleAsync(evt, default); // redelivery of the SAME eventId

        // Decrement applied exactly once.
        Assert.Equal(7, repo.Items.Single().Available);
        Assert.Equal(1, repo.SaveChangesCallCount);
    }

    [Fact]
    public async Task Skips_unknown_sku_but_still_records_event()
    {
        var repo = new FakeStockRepository();
        var inbox = new FakeInboxStore();

        var evt = Event(Guid.NewGuid(), Guid.NewGuid(), "XL", 2);
        await BuildHandler(repo, inbox).HandleAsync(evt, default);

        Assert.Empty(repo.Items);
        Assert.Contains(evt.EventId, inbox.Processed);
    }
}
