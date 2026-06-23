using Basket.Application.Contracts.Abstractions;
using Basket.Application.Contracts.Baskets;

namespace Basket.Application.Baskets;

/// <summary>Query use case: fetch the caller's basket. Returns an empty basket when none exists.</summary>
public sealed class GetBasketUseCase(IBasketRepository baskets)
{
    public async Task<BasketDto> ExecuteAsync(string userId, CancellationToken ct = default)
    {
        var basket = await baskets.GetAsync(userId, ct);
        return basket is null ? BasketDto.Empty(userId) : BasketDto.FromDomain(basket);
    }
}
