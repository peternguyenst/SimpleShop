using Basket.Application.Baskets;
using Basket.Application.Contracts.Baskets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;

namespace Basket.Api.Controllers;

/// <summary>
/// HTTP surface for the caller's basket. Actions ONLY resolve the caller, bind the request, invoke a
/// use-case handler, and map the result to an HTTP response. No business logic, no data access here.
/// Every route is authenticated (any logged-in user); the basket is keyed by the caller's id.
/// </summary>
[ApiController]
[Route("baskets")]
[Authorize]
public class BasketsController(
    ICurrentUser currentUser,
    GetBasketUseCase getBasket,
    AddItemUseCase addItem,
    RemoveItemUseCase removeItem,
    ClearBasketUseCase clearBasket) : ControllerBase
{
    // Resolves the caller's id; GetUserId() throws → 401 via Shared.Auth's handler if the token has none.
    private string UserId => currentUser.GetUserId();

    [HttpGet("me")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var basket = await getBasket.ExecuteAsync(UserId, ct);
        return Ok(basket);
    }

    [HttpPut("me/items")]
    public async Task<IActionResult> AddItem([FromBody] AddItemRequest request, CancellationToken ct)
    {
        // An unknown product throws NotFoundException → 404 via Shared.Telemetry.DomainExceptionHandler.
        var basket = await addItem.ExecuteAsync(
            new AddItemCommand(UserId, request.ProductId, request.Size, request.Quantity), ct);
        return Ok(basket);
    }

    [HttpDelete("me/items/{productId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid productId, [FromQuery] string? size, CancellationToken ct)
    {
        var basket = await removeItem.ExecuteAsync(new RemoveItemCommand(UserId, productId, size ?? string.Empty), ct);
        return basket is null ? NotFound() : Ok(basket);
    }

    [HttpDelete("me")]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        await clearBasket.ExecuteAsync(UserId, ct);
        return NoContent();
    }
}
