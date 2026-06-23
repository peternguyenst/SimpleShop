using FluentValidation;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Application.Contracts.Orders;
using Ordering.Application.Orders;
using Ordering.UnitTests.Doubles;
using Xunit;

namespace Ordering.UnitTests;

public class PlaceOrderUseCaseTests
{
    private static readonly Guid TeeId = Guid.NewGuid();

    private static (PlaceOrderUseCase useCase, FakeOrderRepository repo, FakeEventPublisher outbox, FakeBasketGateway basket)
        Build(BasketSnapshot? basket)
    {
        var repo = new FakeOrderRepository();
        var outbox = new FakeEventPublisher();
        var basketGw = new FakeBasketGateway { Basket = basket };
        var catalogGw = new FakeCatalogGateway();
        catalogGw.Products[TeeId] = new CatalogProduct(TeeId, "Classic Cotton Tee", new[] { "S", "M", "L" });

        var useCase = new PlaceOrderUseCase(
            new PlaceOrderCommandValidator(), basketGw, catalogGw, repo, outbox, repo);
        return (useCase, repo, outbox, basketGw);
    }

    private static BasketSnapshot BasketWithTee(string userId = "user-1") =>
        new(userId, new[] { new BasketLineSnapshot(TeeId, "Classic Cotton Tee", "M", 19.90m, "USD", 2) });

    [Fact]
    public async Task Places_order_enqueues_event_commits_once_and_clears_basket()
    {
        var (useCase, repo, outbox, basket) = Build(BasketWithTee());

        var result = await useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-1"));

        Assert.True(result.Created);
        Assert.Single(repo.Items);
        Assert.Equal(result.Order.Id, repo.Items[0].Id);
        Assert.Equal("Placed", result.Order.Status);
        Assert.Equal(39.80m, result.Order.Total);
        Assert.Equal(1, repo.SaveChangesCallCount);     // single transaction
        Assert.Single(outbox.Published);                 // OrderPlaced enqueued in the same save
        Assert.IsType<OrderPlaced>(outbox.Published[0]);
        Assert.Equal(1, basket.ClearCallCount);
    }

    [Fact]
    public async Task Replaying_same_idempotency_key_returns_original_order_without_a_second_create()
    {
        var (useCase, repo, outbox, basket) = Build(BasketWithTee());

        var first = await useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-dup"));
        var replay = await useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-dup"));

        Assert.True(first.Created);
        Assert.False(replay.Created);
        Assert.Equal(first.Order.Id, replay.Order.Id);
        Assert.Single(repo.Items);                       // no duplicate order
        Assert.Equal(1, repo.SaveChangesCallCount);      // second call short-circuits before save
        Assert.Single(outbox.Published);                  // no second event
    }

    [Fact]
    public async Task Enqueued_event_payload_matches_order()
    {
        var (useCase, _, outbox, _) = Build(BasketWithTee());

        var result = await useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-1"));

        var evt = Assert.IsType<OrderPlaced>(outbox.Published[0]);
        Assert.Equal(result.Order.Id, evt.OrderId);
        Assert.Equal("user-1", evt.UserId);
        var line = Assert.Single(evt.Lines);
        Assert.Equal(TeeId, line.ProductId);
        Assert.Equal("M", line.Size);
        Assert.Equal(2, line.Quantity);
    }

    [Fact]
    public async Task Empty_basket_is_rejected_without_persisting()
    {
        var (useCase, repo, outbox, basket) = Build(basket: null);

        await Assert.ThrowsAsync<ValidationException>(() => useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-1")));

        Assert.Empty(repo.Items);
        Assert.Empty(outbox.Published);
        Assert.Equal(0, repo.SaveChangesCallCount);
        Assert.Equal(0, basket.ClearCallCount);
    }

    [Fact]
    public async Task Unknown_product_is_rejected()
    {
        var stranger = Guid.NewGuid();
        var basket = new BasketSnapshot("user-1",
            new[] { new BasketLineSnapshot(stranger, "Ghost", "M", 10m, "USD", 1) });
        var (useCase, repo, outbox, _) = Build(basket);

        await Assert.ThrowsAsync<ValidationException>(() => useCase.ExecuteAsync(new PlaceOrderCommand("user-1", "idem-1")));

        Assert.Empty(repo.Items);
        Assert.Empty(outbox.Published);
    }
}
