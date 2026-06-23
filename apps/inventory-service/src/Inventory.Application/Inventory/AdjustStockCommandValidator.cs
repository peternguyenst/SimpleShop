using Inventory.Application.Contracts.Inventory;
using FluentValidation;
using Shared.Kernel.Persistence;

namespace Inventory.Application.Inventory;

public sealed class AdjustStockCommandValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Size).NotEmpty().MaximumLength(StringLengths.Tiny);
        RuleFor(x => x.Delta).NotEqual(0).WithMessage("Delta must be non-zero.");
    }
}
