using Catalog.Application.Contracts.Abstractions;
using Catalog.Application.Contracts.Products;

namespace Catalog.Application.Products;

/// <summary>Query use case: list products with optional category filter and paging.</summary>
public sealed class ListProductsUseCase(IProductRepository products)
{
    public async Task<IReadOnlyList<ProductDto>> ExecuteAsync(ListProductsQuery query, CancellationToken ct = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var size = Math.Clamp(query.PageSize, 1, 100);
        var items = await products.ListAsync(query.Category, (page - 1) * size, size, ct);
        return items.Select(ProductDto.FromDomain).ToList();
    }
}
