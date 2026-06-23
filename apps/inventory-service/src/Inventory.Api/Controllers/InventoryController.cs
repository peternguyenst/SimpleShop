using Inventory.Application.Contracts.Inventory;
using Inventory.Application.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;

namespace Inventory.Api.Controllers;

/// <summary>
/// HTTP surface for inventory. Actions ONLY bind the request and invoke a use-case handler, then map the
/// result to an HTTP response. No business logic, no data access here. Reads are public; adjust is admin-only.
/// </summary>
[ApiController]
[Route("inventory")]
public class InventoryController(
    GetProductInventoryUseCase getProductInventory,
    ListInventoryUseCase listInventory,
    AdjustStockUseCase adjustStock) : ControllerBase
{
    [HttpGet("{productId:guid}")]
    public async Task<IActionResult> Get(Guid productId, CancellationToken ct)
    {
        var result = await getProductInventory.ExecuteAsync(productId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? productIds, CancellationToken ct)
    {
        var ids = (productIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
            .Where(g => g is not null)
            .Select(g => g!.Value)
            .Distinct()
            .ToList();

        var result = await listInventory.ExecuteAsync(ids, ct);
        return Ok(result);
    }

    [HttpPost("{productId:guid}/adjust")]
    [Authorize(Policy = PlatformAuth.AdminPolicy)]
    public async Task<IActionResult> Adjust(Guid productId, [FromBody] AdjustStockRequest request, CancellationToken ct)
    {
        var result = await adjustStock.ExecuteAsync(
            new AdjustStockCommand(productId, request.Size, request.Delta), ct);
        return Ok(result);
    }

    /// <summary>Request body for the adjust endpoint (productId comes from the route).</summary>
    public record AdjustStockRequest(string Size, int Delta);
}
