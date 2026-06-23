namespace Ordering.Application.Contracts.Abstractions;

/// <summary>
/// Port over basket-service. Cross-service calls go through Basket.Sdk; the Infrastructure adapter
/// implements this against the typed client so use cases stay free of the SDK's wire types.
/// </summary>
public interface IBasketGateway
{
    /// <summary>Reads the caller's basket. Returns null when the caller has no basket.</summary>
    Task<BasketSnapshot?> GetBasketAsync(string userId, CancellationToken ct = default);

    /// <summary>Clears the caller's basket after a successful checkout.</summary>
    Task ClearBasketAsync(string userId, CancellationToken ct = default);
}

/// <summary>Read model of the caller's basket as seen by ordering.</summary>
public record BasketSnapshot(string UserId, IReadOnlyList<BasketLineSnapshot> Items);

public record BasketLineSnapshot(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    string Currency,
    int Quantity);
