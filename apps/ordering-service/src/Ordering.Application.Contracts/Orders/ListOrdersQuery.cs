namespace Ordering.Application.Contracts.Orders;

/// <summary>List the caller's own orders.</summary>
public record ListOrdersQuery(string UserId);
