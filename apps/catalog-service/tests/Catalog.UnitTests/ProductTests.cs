using Catalog.Domain.Entities;
using Catalog.Domain.ValueObjects;
using Xunit;

namespace Catalog.UnitTests;

public class ProductTests
{
    [Fact]
    public void Create_sets_fields_and_normalizes_currency()
    {
        var product = Product.Create("Tee", "soft", "Tops", Money.Of(19.9m, "usd"), new[] { "S", "M" });

        Assert.Equal("Tee", product.Name);
        Assert.Equal("USD", product.Price.Currency);
        Assert.Equal(19.9m, product.Price.Amount);
        Assert.Equal(new[] { "S", "M" }, product.Sizes);
    }

    [Fact]
    public void Create_without_sizes_throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Product.Create("Tee", "soft", "Tops", Money.Of(10m), Array.Empty<string>()));
    }

    [Fact]
    public void Money_rejects_negative_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.Of(-1m));
    }
}
