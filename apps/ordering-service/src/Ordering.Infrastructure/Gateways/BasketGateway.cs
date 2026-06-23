using Basket.Sdk;
using Ordering.Application.Contracts.Abstractions;

namespace Ordering.Infrastructure.Gateways;

/// <summary>
/// Adapter from the ordering port <see cref="IBasketGateway"/> to the typed <see cref="BasketClient"/>
/// (Basket.Sdk). The only place ordering touches basket's wire contract.
///
/// Basket routes are all <c>/me</c>: the caller is the JWT <c>sub</c> and the calling context's auth
/// header determines whose basket is read/cleared — the SDK takes no userId. The <c>userId</c> on the
/// port is the caller resolved by ordering and is used for parity/diagnostics, not passed to the SDK.
/// </summary>
public sealed class BasketGateway(BasketClient client) : IBasketGateway
{
    public async Task<BasketSnapshot?> GetBasketAsync(string userId, CancellationToken ct = default)
    {
        var basket = await client.GetMyBasketAsync(ct);
        if (basket is null) return null;

        var items = basket.Items
            .Select(i => new BasketLineSnapshot(
                i.ProductId, i.ProductName, i.Size, i.UnitPrice, i.Currency, i.Quantity))
            .ToList();

        return new BasketSnapshot(basket.UserId, items);
    }

    public Task ClearBasketAsync(string userId, CancellationToken ct = default) =>
        client.ClearAsync(ct);
}
