namespace Ordering.Domain.Entities;

/// <summary>Lifecycle of an order. The wire contract serializes the name ("Placed" | "Cancelled").</summary>
public enum OrderStatus
{
    Placed = 0,
    Cancelled = 1,
}
