using FluentValidation;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Application.Contracts.Orders;
using Ordering.Domain.Entities;
using Ordering.Domain.ValueObjects;
using Shared.Messaging;

namespace Ordering.Application.Orders;

/// <summary>
/// Checkout. Reads the caller's basket (Basket.Sdk), validates each line against the catalog
/// (Catalog.Sdk), persists the <see cref="Order"/> AND enqueues the <see cref="OrderPlaced"/> event
/// into the outbox in ONE DB transaction (atomic dual-write), then clears the basket.
/// </summary>
public sealed class PlaceOrderUseCase(
    IValidator<PlaceOrderCommand> validator,
    IBasketGateway basket,
    ICatalogGateway catalog,
    IOrderRepository orders,
    IOutbox outbox,
    IUnitOfWork uow)
{
    public async Task<OrderDto> ExecuteAsync(PlaceOrderCommand cmd, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(cmd, ct);

        var snapshot = await basket.GetBasketAsync(cmd.UserId, ct);
        if (snapshot is null || snapshot.Items.Count == 0)
            throw new ValidationException("Cannot checkout an empty basket.");

        var lineInputs = new List<OrderLineInput>(snapshot.Items.Count);
        foreach (var item in snapshot.Items)
        {
            var product = await catalog.GetProductAsync(item.ProductId, ct)
                ?? throw new ValidationException($"Product {item.ProductId} no longer exists.");

            if (!product.Sizes.Contains(item.Size))
                throw new ValidationException($"Size '{item.Size}' is not available for product {item.ProductId}.");

            lineInputs.Add(new OrderLineInput(
                item.ProductId,
                product.Name,
                item.Size,
                Money.Of(item.UnitPrice, item.Currency),
                item.Quantity));
        }

        var order = Order.Place(cmd.UserId, lineInputs, DateTimeOffset.UtcNow);
        await orders.AddAsync(order, ct);

        var evt = new OrderPlaced(
            order.Id,
            order.UserId,
            order.Lines.Select(l => new OrderPlacedLine(l.ProductId, l.Size, l.Quantity)).ToList());
        await outbox.EnqueueAsync(evt, ct);

        // Single transaction: the order rows AND the outbox row commit together (or not at all).
        await uow.SaveChangesAsync(ct);

        // Best-effort post-commit cleanup; the order is already durable + the event queued. NOTE: this is
        // NOT compensated — if ClearBasketAsync fails the basket stays populated and the user could
        // re-checkout the same basket → a duplicate order. Acceptable for the lab; a production system
        // would clear via an OrderPlaced consumer (idempotent) or add a client-supplied idempotency key.
        await basket.ClearBasketAsync(cmd.UserId, ct);

        return OrderDto.FromDomain(order);
    }
}
