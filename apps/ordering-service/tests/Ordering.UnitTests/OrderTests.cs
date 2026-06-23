using Ordering.Domain.Entities;
using Ordering.Domain.ValueObjects;
using Xunit;

namespace Ordering.UnitTests;

public class OrderTests
{
    private static OrderLineInput Line(decimal price, int qty, string size = "M") =>
        new(Guid.NewGuid(), "Tee", size, Money.Of(price), qty);

    [Fact]
    public void Place_sets_status_and_computes_total()
    {
        var order = Order.Place("user-1", new[] { Line(19.90m, 2), Line(45.00m, 1) }, DateTimeOffset.UtcNow);

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal("user-1", order.UserId);
        Assert.Equal(2, order.Lines.Count);
        Assert.Equal(84.80m, order.Total.Amount);
    }

    [Fact]
    public void Line_total_is_unit_price_times_quantity()
    {
        var order = Order.Place("user-1", new[] { Line(19.90m, 3) }, DateTimeOffset.UtcNow);

        Assert.Equal(59.70m, order.Lines.First().LineTotal.Amount);
    }

    [Fact]
    public void Place_without_lines_throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Order.Place("user-1", Array.Empty<OrderLineInput>(), DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Place_without_user_throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Order.Place("", new[] { Line(10m, 1) }, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Line_with_nonpositive_quantity_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Order.Place("user-1", new[] { Line(10m, 0) }, DateTimeOffset.UtcNow));
    }
}
