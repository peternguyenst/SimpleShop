namespace Ordering.Application.Contracts.Orders;

/// <summary>Fetch one order by id, scoped to the caller (an order is only visible to its owner).</summary>
public record GetOrderQuery(Guid OrderId, string UserId);
