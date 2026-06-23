using Basket.Domain.Entities;
using Basket.Domain.ValueObjects;
using Xunit;

namespace Basket.UnitTests;

public class CustomerBasketTests
{
    [Fact]
    public void AddItem_creates_line_and_computes_total()
    {
        var basket = CustomerBasket.ForUser("user-1");

        basket.AddItem(Guid.NewGuid(), "Tee", "M", Money.Of(19.90m), 2);

        Assert.Single(basket.Items);
        Assert.Equal(39.80m, basket.Total);
    }

    [Fact]
    public void AddItem_same_product_and_size_increments_quantity()
    {
        var basket = CustomerBasket.ForUser("user-1");
        var productId = Guid.NewGuid();

        basket.AddItem(productId, "Tee", "M", Money.Of(10m), 1);
        basket.AddItem(productId, "Tee", "M", Money.Of(10m), 2);

        Assert.Single(basket.Items);
        Assert.Equal(3, basket.Items.First().Quantity);
    }

    [Fact]
    public void AddItem_different_size_creates_separate_line()
    {
        var basket = CustomerBasket.ForUser("user-1");
        var productId = Guid.NewGuid();

        basket.AddItem(productId, "Tee", "M", Money.Of(10m), 1);
        basket.AddItem(productId, "Tee", "L", Money.Of(10m), 1);

        Assert.Equal(2, basket.Items.Count);
    }

    [Fact]
    public void RemoveItem_removes_matching_line()
    {
        var basket = CustomerBasket.ForUser("user-1");
        var productId = Guid.NewGuid();
        basket.AddItem(productId, "Tee", "M", Money.Of(10m), 1);

        var removed = basket.RemoveItem(productId, "M");

        Assert.True(removed);
        Assert.Empty(basket.Items);
    }

    [Fact]
    public void RemoveItem_returns_false_when_absent()
    {
        var basket = CustomerBasket.ForUser("user-1");

        Assert.False(basket.RemoveItem(Guid.NewGuid(), "M"));
    }

    [Fact]
    public void ForUser_requires_user_id()
    {
        Assert.Throws<ArgumentException>(() => CustomerBasket.ForUser(""));
    }

    [Fact]
    public void AddItem_rejects_non_positive_quantity()
    {
        var basket = CustomerBasket.ForUser("user-1");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            basket.AddItem(Guid.NewGuid(), "Tee", "M", Money.Of(10m), 0));
    }
}
