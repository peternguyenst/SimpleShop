using Catalog.Application.Contracts.Products;
using FluentValidation;
using Shared.Kernel.Persistence;

namespace Catalog.Application.Products;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(StringLengths.Medium);
        RuleFor(x => x.Description).MaximumLength(StringLengths.VeryLong);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(StringLengths.Short);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3).WithMessage("Currency must be a 3-letter ISO code.");
        RuleFor(x => x.Sizes).NotEmpty().WithMessage("At least one size is required.");
        RuleForEach(x => x.Sizes).NotEmpty().MaximumLength(StringLengths.Tiny);
    }
}
