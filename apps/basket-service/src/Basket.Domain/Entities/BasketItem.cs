using Basket.Domain.ValueObjects;

namespace Basket.Domain.Entities;

/// <summary>
/// A single line in a basket, identified by (ProductId, Size). Price + name are snapshotted
/// from catalog at add-time so the cart total is stable regardless of later catalog changes.
/// </summary>
public class BasketItem
{
    // Parameterless ctor for (de)serialization out of the cache store.
    private BasketItem() { }

    private BasketItem(Guid productId, string productName, string size, Money unitPrice, int quantity)
    {
        ProductId = productId;
        ProductName = productName;
        Size = size;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = default!;
    public string Size { get; private set; } = default!;
    public Money UnitPrice { get; private set; } = default!;
    public int Quantity { get; private set; }

    public decimal LineTotal => UnitPrice.Amount * Quantity;

    public static BasketItem Create(Guid productId, string productName, string size, Money unitPrice, int quantity)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(size)) throw new ArgumentException("Size is required.", nameof(size));
        if (quantity < 1) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");
        return new BasketItem(productId, productName?.Trim() ?? string.Empty, size.Trim(), unitPrice, quantity);
    }

    public void SetQuantity(int quantity)
    {
        if (quantity < 1) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");
        Quantity = quantity;
    }
}
