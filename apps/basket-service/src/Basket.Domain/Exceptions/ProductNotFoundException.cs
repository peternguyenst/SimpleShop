namespace Basket.Domain.Exceptions;

/// <summary>Raised when an add-item references a product catalog-service does not know about (→ 404).</summary>
public sealed class ProductNotFoundException(Guid productId)
    : Exception($"Product '{productId}' was not found in the catalog.")
{
    public Guid ProductId { get; } = productId;
}
