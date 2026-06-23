using Inventory.Application.Contracts.Abstractions;
using Inventory.Application.Contracts.Inventory;
using Inventory.Domain.Entities;
using FluentValidation;
using Shared.Kernel;

namespace Inventory.Application.Inventory;

/// <summary>
/// Command use case: admin adjusts stock for one SKU by a signed delta. Creates the SKU row on first
/// adjust, then the domain enforces the non-negative invariant. Returns the product's full stock view.
/// </summary>
public sealed class AdjustStockUseCase(
    IValidator<AdjustStockCommand> validator,
    IStockRepository stock,
    IUnitOfWork uow)
{
    public async Task<InventoryDto> ExecuteAsync(AdjustStockCommand cmd, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(cmd, ct);

        var item = await stock.GetBySkuAsync(cmd.ProductId, cmd.Size, ct);
        if (item is null)
        {
            item = StockItem.Create(cmd.ProductId, cmd.Size);
            await stock.AddAsync(item, ct);
        }

        // Domain enforces the non-negative invariant via InvalidOperationException; translate that to a
        // ConflictException here (Application layer) so it surfaces as HTTP 409, not 500. Domain stays pure.
        try
        {
            item.Adjust(cmd.Delta);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await uow.SaveChangesAsync(ct);

        var items = await stock.GetByProductAsync(cmd.ProductId, ct);
        return InventoryDto.FromDomain(cmd.ProductId, items);
    }
}
