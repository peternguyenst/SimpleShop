using Inventory.Application.Inventory;
using Inventory.Domain.Entities;
using Inventory.UnitTests.Doubles;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Inventory.UnitTests;

public class OrderPlacedHandlerTests
{
    // The handler only applies the EFFECT; inbox dedup + commit are the transactional inbox processor's job
    // (covered by OrderPlacedConsumerTests against real Postgres).
    private static OrderPlacedHandler BuildHandler(FakeStockRepository repo) =>
        new(repo, NullLogger<OrderPlacedHandler>.Instance);

    private static OrderPlacedEvent Event(Guid productId, string size, int qty) => new()
    {
        EventId = Guid.NewGuid(),
        OrderId = Guid.NewGuid(),
        UserId = "user-1",
        Lines = [new OrderPlacedLine { ProductId = productId, Size = size, Quantity = qty }],
    };

    [Fact]
    public async Task Decrements_stock_per_line()
    {
        var repo = new FakeStockRepository();
        var pid = Guid.NewGuid();
        repo.Items.Add(StockItem.Create(pid, "M", 10));

        await BuildHandler(repo).HandleAsync(Event(pid, "M", 3), default);

        Assert.Equal(7, repo.Items.Single().Available);
    }

    [Fact]
    public async Task Skips_unknown_sku_without_throwing()
    {
        var repo = new FakeStockRepository();

        await BuildHandler(repo).HandleAsync(Event(Guid.NewGuid(), "XL", 2), default);

        Assert.Empty(repo.Items);
    }
}
