using Basket.Domain.Entities;
using Basket.Domain.ValueObjects;

namespace Basket.Infrastructure.Persistence;

/// <summary>
/// JSON-serializable shape stored in Redis via <c>ICacheStore</c>. Kept separate from the domain
/// aggregate (which has private setters / invariant-enforcing ctors) so serialization stays trivial.
/// Maps to/from <see cref="CustomerBasket"/>.
/// </summary>
internal sealed record BasketRecord(string UserId, List<BasketItemRecord> Items)
{
    public static BasketRecord FromDomain(CustomerBasket basket) =>
        new(basket.UserId,
            basket.Items.Select(BasketItemRecord.FromDomain).ToList());

    public CustomerBasket ToDomain()
    {
        var basket = CustomerBasket.ForUser(UserId);
        foreach (var item in Items)
            basket.AddItem(item.ProductId, item.ProductName, item.Size, Money.Of(item.UnitPrice, item.Currency), item.Quantity);
        return basket;
    }
}

internal sealed record BasketItemRecord(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    string Currency,
    int Quantity)
{
    public static BasketItemRecord FromDomain(BasketItem i) =>
        new(i.ProductId, i.ProductName, i.Size, i.UnitPrice.Amount, i.UnitPrice.Currency, i.Quantity);
}
