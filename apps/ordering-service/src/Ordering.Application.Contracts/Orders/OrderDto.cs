using Ordering.Domain.Entities;

namespace Ordering.Application.Contracts.Orders;

/// <summary>Internal read model returned by order use cases. Mapped from the domain aggregate.</summary>
public record OrderDto(
    Guid Id,
    string UserId,
    string Status,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineDto> Lines,
    decimal Total)
{
    public static OrderDto FromDomain(Order o) =>
        new(o.Id,
            o.UserId,
            o.Status.ToString(),
            o.PlacedAt,
            o.Lines.Select(OrderLineDto.FromDomain).ToList(),
            o.Total.Amount);
}

public record OrderLineDto(
    Guid ProductId,
    string ProductName,
    string Size,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal)
{
    public static OrderLineDto FromDomain(OrderLine l) =>
        new(l.ProductId, l.ProductName, l.Size, l.UnitPrice.Amount, l.Quantity, l.LineTotal.Amount);
}
