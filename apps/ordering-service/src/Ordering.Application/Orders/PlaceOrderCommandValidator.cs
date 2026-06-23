using FluentValidation;
using Ordering.Application.Contracts.Orders;
using Shared.Kernel.Persistence;

namespace Ordering.Application.Orders;

public sealed class PlaceOrderCommandValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(StringLengths.Medium);
    }
}
