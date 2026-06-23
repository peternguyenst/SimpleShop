using Catalog.Application.Contracts.Products;
using Catalog.Application.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;

namespace Catalog.Api.Controllers;

/// <summary>
/// HTTP surface for products. Actions ONLY bind the request and invoke a use-case handler,
/// then map the result to an HTTP response. No business logic, no data access here.
/// </summary>
[ApiController]
[Route("products")]
public class ProductsController(
    ListProductsUseCase listProducts,
    GetProductByIdUseCase getProductById,
    CreateProductUseCase createProduct) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? category, [FromQuery] int page, [FromQuery] int pageSize, CancellationToken ct)
    {
        var result = await listProducts.ExecuteAsync(
            new ListProductsQuery(category, page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}", Name = "GetProductById")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var product = await getProductById.ExecuteAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    [Authorize(Policy = PlatformAuth.AdminPolicy)]
    public async Task<IActionResult> Create([FromBody] CreateProductCommand command, CancellationToken ct)
    {
        var id = await createProduct.ExecuteAsync(command, ct);
        return CreatedAtRoute("GetProductById", new { id }, new { id });
    }
}
