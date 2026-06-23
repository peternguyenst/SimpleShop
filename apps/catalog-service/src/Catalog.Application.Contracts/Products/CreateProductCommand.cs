namespace Catalog.Application.Contracts.Products;

public record CreateProductCommand(
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency,
    IReadOnlyCollection<string> Sizes);
