using Ordering.Domain.Common;
using Ordering.Domain.ValueObjects;

namespace Ordering.Domain.Entities;

/// <summary>
/// A placed order owned by a single user. Lines capture the price at checkout time
/// (ordering does not re-read catalog after the fact). Stock is owned by inventory-service.
/// </summary>
public class Order : Entity
{
    private readonly List<OrderLine> _lines = new();

    // EF Core materialization ctor.
    private Order() { }

    private Order(string userId, DateTimeOffset placedAt, string? idempotencyKey)
    {
        UserId = userId;
        Status = OrderStatus.Placed;
        PlacedAt = placedAt;
        IdempotencyKey = idempotencyKey;
    }

    public string UserId { get; private set; } = default!;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }

    /// <summary>Caller-supplied checkout idempotency key (unique). Null for non-checkout-created orders (e.g. tests).</summary>
    public string? IdempotencyKey { get; private set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    /// <summary>Order total = sum of line totals. All lines share one currency (the basket's).</summary>
    public Money Total
    {
        get
        {
            var currency = _lines.Count > 0 ? _lines[0].UnitPrice.Currency : "USD";
            return Money.Of(_lines.Sum(l => l.LineTotal.Amount), currency);
        }
    }

    /// <summary>Factory: build a placed order from validated checkout lines. Enforces a non-empty order.</summary>
    public static Order Place(
        string userId, IEnumerable<OrderLineInput> lines, DateTimeOffset placedAt, string? idempotencyKey = null)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("UserId is required.", nameof(userId));
        var lineList = (lines ?? Enumerable.Empty<OrderLineInput>()).ToList();
        if (lineList.Count == 0) throw new ArgumentException("An order needs at least one line.", nameof(lines));

        var order = new Order(userId.Trim(), placedAt, idempotencyKey);
        foreach (var l in lineList)
            order._lines.Add(OrderLine.Create(l.ProductId, l.ProductName, l.Size, l.UnitPrice, l.Quantity));
        return order;
    }

    public void Cancel() => Status = OrderStatus.Cancelled;
}

/// <summary>Validated input for a single order line, assembled by the checkout use case before placing.</summary>
public readonly record struct OrderLineInput(Guid ProductId, string ProductName, string Size, Money UnitPrice, int Quantity);
