using Ordering.Domain.Common;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Entities;

/// <summary>A single line of an <see cref="Order"/>: a product/size at a captured unit price and quantity.</summary>
public class OrderLine : Entity
{
    // EF Core materialization ctor.
    private OrderLine() { }

    private OrderLine(Guid productId, string productName, string size, Money unitPrice, int quantity)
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

    /// <summary>Line total = unit price × quantity, in the line's currency.</summary>
    public Money LineTotal => Money.Of(UnitPrice.Amount * Quantity, UnitPrice.Currency);

    internal static OrderLine Create(Guid productId, string productName, string size, Money unitPrice, int quantity)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(size)) throw new ArgumentException("Size is required.", nameof(size));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        return new OrderLine(productId, productName?.Trim() ?? string.Empty, size.Trim(), unitPrice, quantity);
    }
}
