using Catalog.Domain.Entities;

namespace Catalog.Application.Contracts.Products;

/// <summary>Internal read model returned by query use cases. Mapped from the domain entity.</summary>
public record ProductDto(
    Guid Id,
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency,
    IReadOnlyCollection<string> Sizes)
{
    public static ProductDto FromDomain(Product p) =>
        new(p.Id, p.Name, p.Description, p.Category, p.Price.Amount, p.Price.Currency, p.Sizes);
}
