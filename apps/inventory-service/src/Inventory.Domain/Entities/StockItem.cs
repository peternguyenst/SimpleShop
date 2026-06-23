using Inventory.Domain.Common;

namespace Inventory.Domain.Entities;

/// <summary>
/// Stock for a single SKU = (productId, size). Quantity on hand is never negative;
/// adjustments and order-driven decrements go through the domain methods so the invariant holds.
/// </summary>
public class StockItem : Entity
{
    // EF Core materialization ctor.
    private StockItem() { }

    private StockItem(Guid productId, string size, int available)
    {
        ProductId = productId;
        Size = size;
        Available = available;
    }

    public Guid ProductId { get; private set; }
    public string Size { get; private set; } = default!;
    public int Available { get; private set; }

    public static StockItem Create(Guid productId, string size, int available = 0)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(size)) throw new ArgumentException("Size is required.", nameof(size));
        if (available < 0) throw new ArgumentOutOfRangeException(nameof(available), "Available cannot be negative.");
        return new StockItem(productId, size.Trim(), available);
    }

    /// <summary>Applies a signed delta (admin adjust). Result must not go below zero.</summary>
    public void Adjust(int delta)
    {
        var next = Available + delta;
        if (next < 0) throw new InvalidOperationException("Stock cannot go negative.");
        Available = next;
    }

    /// <summary>Decrements by a positive quantity (order fulfilment). Clamps at zero (oversell tolerance).</summary>
    public void Decrement(int quantity)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        Available = Math.Max(0, Available - quantity);
    }
}
