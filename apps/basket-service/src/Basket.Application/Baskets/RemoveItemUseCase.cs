using Basket.Application.Contracts.Abstractions;
using Basket.Application.Contracts.Baskets;

namespace Basket.Application.Baskets;

/// <summary>
/// Command use case: remove a (productId, size) line from the caller's basket. Returns null when the
/// basket or the line does not exist (→ 404), otherwise the updated basket.
/// </summary>
public sealed class RemoveItemUseCase(IBasketRepository baskets)
{
    public async Task<BasketDto?> ExecuteAsync(RemoveItemCommand cmd, CancellationToken ct = default)
    {
        var basket = await baskets.GetAsync(cmd.UserId, ct);
        if (basket is null) return null;

        if (!basket.RemoveItem(cmd.ProductId, cmd.Size)) return null;

        await baskets.SaveAsync(basket, ct);
        return BasketDto.FromDomain(basket);
    }
}
