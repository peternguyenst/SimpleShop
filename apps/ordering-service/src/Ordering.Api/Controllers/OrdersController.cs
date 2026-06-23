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
    public async Task<IActionResult> Place(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken ct)
    {
        // [Authorize] guarantees an authenticated principal, but a token without a 'sub' claim has no
        // user id — that's an invalid identity, so map it to 401 before invoking the use case.
        if (currentUser.UserId is not { } userId) return Unauthorized();

        // The key is required; a blank/missing header fails validation → 400. A replay returns 200 with the
        // original order; a first creation returns 201.
        var result = await placeOrder.ExecuteAsync(
            new PlaceOrderCommand(userId, idempotencyKey ?? string.Empty), ct);

        return result.Created
            ? CreatedAtRoute("GetOrderById", new { id = result.Order.Id }, result.Order)
            : Ok(result.Order);
    }

    [HttpGet("{id:guid}", Name = "GetOrderById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId) return Unauthorized();

        var order = await getOrder.ExecuteAsync(new GetOrderQuery(id, userId), ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId) return Unauthorized();

        var orders = await listOrders.ExecuteAsync(new ListOrdersQuery(userId), ct);
        return Ok(orders);
    }
}
