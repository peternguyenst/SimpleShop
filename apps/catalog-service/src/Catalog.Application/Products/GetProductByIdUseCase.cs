using Catalog.Application.Contracts.Abstractions;
using Catalog.Application.Contracts.Products;

namespace Catalog.Application.Products;

/// <summary>Query use case: fetch a single product by id. Returns null when not found.</summary>
public sealed class GetProductByIdUseCase(IProductRepository products)
{
    public async Task<ProductDto?> ExecuteAsync(Guid id, CancellationToken ct = default)
    {
        var product = await products.GetByIdAsync(id, ct);
        return product is null ? null : ProductDto.FromDomain(product);
    }
}
