using Basket.Application.Contracts.Baskets;
using FluentValidation;
using Shared.Kernel.Persistence;

namespace Basket.Application.Baskets;

public sealed class AddItemCommandValidator : AbstractValidator<AddItemCommand>
{
    public AddItemCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty().WithMessage("A productId is required.");
        RuleFor(x => x.Size).NotEmpty().MaximumLength(StringLengths.Tiny);
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Quantity must be at least 1.");
    }
}
