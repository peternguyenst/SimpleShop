using Catalog.Application.Contracts.Abstractions;
using Catalog.Application.Contracts.Products;
using Catalog.Domain.Entities;
using Catalog.Domain.ValueObjects;
using FluentValidation;

namespace Catalog.Application.Products;

/// <summary>Command use case: create a product. Validates input, then domain enforces invariants.</summary>
public sealed class CreateProductUseCase(
    IValidator<CreateProductCommand> validator,
    IProductRepository products,
    IUnitOfWork uow)
{
    public async Task<Guid> ExecuteAsync(CreateProductCommand cmd, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(cmd, ct);

        var product = Product.Create(
            cmd.Name,
            cmd.Description,
            cmd.Category,
            Money.Of(cmd.Price, cmd.Currency),
            cmd.Sizes);

        await products.AddAsync(product, ct);
        await uow.SaveChangesAsync(ct);
        return product.Id;
    }
}
