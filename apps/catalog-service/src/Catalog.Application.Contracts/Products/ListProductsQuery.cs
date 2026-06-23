namespace Catalog.Application.Contracts.Products;

public record ListProductsQuery(string? Category, int Page = 1, int PageSize = 20);
