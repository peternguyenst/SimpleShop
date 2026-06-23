using Shared.Kernel.Persistence;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(StringLengths.Medium).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(StringLengths.VeryLong);
        builder.Property(p => p.Category).HasMaxLength(StringLengths.Short).IsRequired();

        // Money is a value object -> mapped inline as columns (no separate table, no key).
        builder.ComplexProperty(p => p.Price, price =>
        {
            price.Property(m => m.Amount).HasColumnName("price_amount").HasPrecision(18, 2);
            price.Property(m => m.Currency).HasColumnName("price_currency").HasMaxLength(StringLengths.Tiny);
        });

        // Sizes is a simple collection of strings -> stored as a single column; bound each element too.
        builder.PrimitiveCollection(p => p.Sizes).HasColumnName("sizes").ElementType().HasMaxLength(StringLengths.Tiny);

        builder.HasIndex(p => p.Category);
    }
}
