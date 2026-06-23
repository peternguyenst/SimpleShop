using Inventory.Domain.Entities;
using Xunit;

namespace Inventory.UnitTests;

public class StockItemTests
{
    [Fact]
    public void Create_sets_fields_and_trims_size()
    {
        var pid = Guid.NewGuid();
        var item = StockItem.Create(pid, " M ", 5);

        Assert.Equal(pid, item.ProductId);
        Assert.Equal("M", item.Size);
        Assert.Equal(5, item.Available);
    }

    [Fact]
    public void Adjust_increases_and_decreases()
    {
        var item = StockItem.Create(Guid.NewGuid(), "M", 10);
        item.Adjust(5);
        Assert.Equal(15, item.Available);
        item.Adjust(-12);
        Assert.Equal(3, item.Available);
    }

    [Fact]
    public void Adjust_below_zero_throws()
    {
        var item = StockItem.Create(Guid.NewGuid(), "M", 2);
        Assert.Throws<InvalidOperationException>(() => item.Adjust(-3));
    }

    [Fact]
    public void Decrement_clamps_at_zero()
    {
        var item = StockItem.Create(Guid.NewGuid(), "M", 2);
        item.Decrement(5);
        Assert.Equal(0, item.Available);
    }

    [Fact]
    public void Create_without_size_throws()
    {
        Assert.Throws<ArgumentException>(() => StockItem.Create(Guid.NewGuid(), "", 0));
    }
}
