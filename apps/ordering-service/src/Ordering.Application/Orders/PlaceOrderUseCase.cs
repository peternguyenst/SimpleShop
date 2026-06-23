using FluentValidation;
using Ordering.Application.Contracts.Abstractions;
using Ordering.Application.Contracts.Orders;
using Ordering.Domain.Entities;
using Ordering.Domain.ValueObjects;
using Shared.Kernel;
using Shared.Messaging;

namespace Ordering.Application.Orders;

/// <summary>
/// Checkout. Idempotent on the caller-supplied key: a replay returns the original order. Otherwise reads
/// the caller's basket (Basket.Sdk), validates each line against the catalog (Catalog.Sdk), persists the
/// <see cref="Order"/> AND enqueues the <see cref="OrderPlaced"/> event into the outbox in ONE DB
/// transaction (atomic dual-write). The basket is cleared synchronously here AND reliably via the
/// OrderPlaced consumer in basket-service, so a failed synchronous clear self-heals.
/// </summary>
public sealed class PlaceOrderUseCase(
    IValidator<PlaceOrderCommand> validator,
    IBasketGateway basket,
    ICatalogGateway catalog,
    IOrderRepository orders,
    IIntegrationEventPublisher events,
    IUnitOfWork uow)
{
    public async Task<PlaceOrderResult> ExecuteAsync(PlaceOrderCommand cmd, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(cmd, ct);

        // Idempotent replay: the same Idempotency-Key returns the order it already created.
        var existing = await orders.GetByIdempotencyKeyAsync(cmd.IdempotencyKey, ct);
        if (existing is not null) return new PlaceOrderResult(OrderDto.FromDomain(existing), Created: false);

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

        var order = Order.Place(cmd.UserId, lineInputs, DateTimeOffset.UtcNow, cmd.IdempotencyKey);
        await orders.AddAsync(order, ct);

        // Publish the integration event. The transparent outbox interceptor (Shared.Messaging.Postgres)
        // writes it to the outbox table in the SAME SaveChanges below — the use case never touches an outbox.
        events.Publish(new OrderPlaced(
            order.Id,
            order.UserId,
            order.Lines.Select(l => new OrderPlacedLine(l.ProductId, l.Size, l.Quantity)).ToList()));

        try
        {
            // Single transaction: the order rows AND the outbox row commit together (or not at all).
            await uow.SaveChangesAsync(ct);
        }
        catch (ConflictException)
        {
            // A concurrent request with the same Idempotency-Key won the race (unique-index violation,
            // translated by the UnitOfWork). Return the order that one created — still idempotent.
            var winner = await orders.GetByIdempotencyKeyAsync(cmd.IdempotencyKey, ct);
            if (winner is null) throw;
            return new PlaceOrderResult(OrderDto.FromDomain(winner), Created: false);
        }

        // Fast-path UX cleanup. Reliability comes from basket-service consuming OrderPlaced (idempotent),
        // so even if this synchronous clear fails the basket is still emptied by the event.
        await basket.ClearBasketAsync(cmd.UserId, ct);

        return new PlaceOrderResult(OrderDto.FromDomain(order), Created: true);
    }
}
