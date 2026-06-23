using Basket.Application.Contracts.Abstractions;
using Basket.Application.Contracts.Baskets;
using Basket.Domain.Entities;
using Basket.Domain.ValueObjects;
using FluentValidation;
using Shared.Kernel;

namespace Basket.Application.Baskets;

/// <summary>
/// Command use case: add (or increment) a line in the caller's basket. Validates input, resolves the
/// product's name + price from catalog-service, then the domain enforces line invariants.
/// </summary>
public sealed class AddItemUseCase(
    IValidator<AddItemCommand> validator,
    IBasketRepository baskets,
    ICatalogGateway catalog)
{
    public async Task<BasketDto> ExecuteAsync(AddItemCommand cmd, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(cmd, ct);

        var product = await catalog.GetProductAsync(cmd.ProductId, ct)
            ?? throw new NotFoundException($"Product '{cmd.ProductId}' was not found in the catalog.");

        var basket = await baskets.GetAsync(cmd.UserId, ct) ?? CustomerBasket.ForUser(cmd.UserId);

        basket.AddItem(
            product.Id,
            product.Name,
            cmd.Size,
            Money.Of(product.Price, product.Currency),
            cmd.Quantity);

        await baskets.SaveAsync(basket, ct);
        return BasketDto.FromDomain(basket);
    }
}
