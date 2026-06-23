using Ordering.Application.Contracts.Abstractions;
using Ordering.Application.Contracts.Orders;

namespace Ordering.Application.Orders;

/// <summary>Query use case: fetch one order, scoped to its owner. Returns null when missing or not the caller's.</summary>
public sealed class GetOrderUseCase(IOrderRepository orders)
{
    public async Task<OrderDto?> ExecuteAsync(GetOrderQuery query, CancellationToken ct = default)
    {
        var order = await orders.GetByIdAsync(query.OrderId, ct);
        if (order is null || order.UserId != query.UserId) return null;
        return OrderDto.FromDomain(order);
    }
}
