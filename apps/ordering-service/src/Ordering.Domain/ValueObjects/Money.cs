namespace Ordering.Domain.ValueObjects;

/// <summary>Immutable money value object (amount + ISO currency code).</summary>
public record Money(decimal Amount, string Currency)
{
    public static Money Of(decimal amount, string currency = "USD")
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
        if (string.IsNullOrWhiteSpace(currency)) throw new ArgumentException("Currency is required.", nameof(currency));
        return new Money(amount, currency.ToUpperInvariant());
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
