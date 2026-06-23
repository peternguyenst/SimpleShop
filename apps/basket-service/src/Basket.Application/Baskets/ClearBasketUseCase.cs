using Basket.Application.Contracts.Abstractions;

namespace Basket.Application.Baskets;

/// <summary>Command use case: delete the caller's whole basket (→ 204, idempotent).</summary>
public sealed class ClearBasketUseCase(IBasketRepository baskets)
{
    public Task ExecuteAsync(string userId, CancellationToken ct = default) =>
        baskets.DeleteAsync(userId, ct);
}
