using Basket.Domain.ValueObjects;

namespace Basket.Domain.Entities;

/// <summary>
/// A customer's cart, identified by the caller's user id (the JWT <c>sub</c>). The aggregate root
/// owns its lines and enforces line uniqueness by (productId, size). Stored in Redis as a whole.
/// </summary>
public class CustomerBasket
{
    private readonly List<BasketItem> _items = new();

    // Parameterless ctor for (de)serialization out of the cache store.
    private CustomerBasket() { }

    private CustomerBasket(string userId) => UserId = userId;

    public string UserId { get; private set; } = default!;
    public IReadOnlyCollection<BasketItem> Items => _items.AsReadOnly();

    public decimal Total => _items.Sum(i => i.LineTotal);

    public static CustomerBasket ForUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("UserId is required.", nameof(userId));
        return new CustomerBasket(userId);
    }

    /// <summary>
    /// Adds the quantity to a matching (productId, size) line, or creates the line. Price/name are
    /// re-snapshotted from the supplied catalog values each time.
    /// </summary>
    public void AddItem(Guid productId, string productName, string size, Money unitPrice, int quantity)
    {
        var existing = _items.FirstOrDefault(i => i.ProductId == productId && i.Size == size);
        if (existing is null)
        {
            _items.Add(BasketItem.Create(productId, productName, size, unitPrice, quantity));
        }
        else
        {
            existing.SetQuantity(existing.Quantity + quantity);
        }
    }

    /// <summary>Removes the matching (productId, size) line. No-op if absent.</summary>
    public bool RemoveItem(Guid productId, string size)
    {
        var existing = _items.FirstOrDefault(i => i.ProductId == productId && i.Size == size);
        if (existing is null) return false;
        _items.Remove(existing);
        return true;
    }
}
