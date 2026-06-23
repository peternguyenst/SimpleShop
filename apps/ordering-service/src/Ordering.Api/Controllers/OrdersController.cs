using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Contracts.Orders;
using Ordering.Application.Orders;
using Shared.Auth;

namespace Ordering.Api.Controllers;

/// <summary>
/// HTTP surface for orders. Actions ONLY resolve the caller, bind the request and invoke a use-case
/// handler, then map the result to an HTTP response. No business logic, no data access here.
/// All endpoints are authenticated (the caller's identity is the JWT <c>sub</c> via <see cref="ICurrentUser"/>).
/// </summary>
[ApiController]
[Route("orders")]
[Authorize]
public class OrdersController(
    PlaceOrderUseCase placeOrder,
    GetOrderUseCase getOrder,
    ListOrdersUseCase listOrders,
    ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Place(CancellationToken ct)
    {
        var order = await placeOrder.ExecuteAsync(new PlaceOrderCommand(currentUser.UserId), ct);
        return CreatedAtRoute("GetOrderById", new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}", Name = "GetOrderById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var order = await getOrder.ExecuteAsync(new GetOrderQuery(id, currentUser.UserId), ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var orders = await listOrders.ExecuteAsync(new ListOrdersQuery(currentUser.UserId), ct);
        return Ok(orders);
    }
}
