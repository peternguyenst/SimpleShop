using Shared.Kernel.Persistence;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("stock_items");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ProductId).IsRequired();
        builder.Property(s => s.Size).HasMaxLength(StringLengths.Tiny).IsRequired();
        builder.Property(s => s.Available).IsRequired();

        // A SKU = (productId, size) is unique; also the lookup path for reads and decrements.
        builder.HasIndex(s => new { s.ProductId, s.Size }).IsUnique();
    }
}
