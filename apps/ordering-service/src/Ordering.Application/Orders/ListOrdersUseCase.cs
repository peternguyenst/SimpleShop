using Ordering.Application.Contracts.Abstractions;
using Ordering.Application.Contracts.Orders;

namespace Ordering.Application.Orders;

/// <summary>Query use case: list the caller's own orders.</summary>
public sealed class ListOrdersUseCase(IOrderRepository orders)
{
    public async Task<IReadOnlyList<OrderDto>> ExecuteAsync(ListOrdersQuery query, CancellationToken ct = default)
    {
        var items = await orders.ListByUserAsync(query.UserId, ct);
        return items.Select(OrderDto.FromDomain).ToList();
    }
}
