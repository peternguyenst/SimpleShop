using Basket.Domain.Entities;

namespace Basket.Application.Contracts.Baskets;

/// <summary>Internal read model returned by basket use cases. Mapped from the domain aggregate.</summary>
public record BasketDto(
    string UserId,
    IReadOnlyCollection<BasketItemDto> Items,
    decimal Total)
{
    public static BasketDto FromDomain(CustomerBasket basket) =>
        new(basket.UserId,
            basket.Items.Select(BasketItemDto.FromDomain).ToList(),
            basket.Total);

    /// <summary>An empty basket for a user who has none yet (GET returns 200 + empty per the contract).</summary>
    public static BasketDto Empty(string userId) => new(userId, [], 0m);
}

public record BasketItemDto(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    decimal LineTotal)
{
    public static BasketItemDto FromDomain(BasketItem i) =>
        new(i.ProductId, i.ProductName, i.Size, i.UnitPrice.Amount, i.UnitPrice.Currency, i.Quantity, i.LineTotal);
}
