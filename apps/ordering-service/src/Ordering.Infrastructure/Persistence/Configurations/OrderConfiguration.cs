using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain.Entities;
using Shared.Kernel.Persistence;

namespace Ordering.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.UserId).HasMaxLength(StringLengths.Medium).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(StringLengths.Tiny).IsRequired();
        builder.Property(o => o.PlacedAt).IsRequired();
        builder.Property(o => o.IdempotencyKey).HasMaxLength(StringLengths.Short);

        builder.HasIndex(o => o.UserId);
        // Unique so the same checkout (Idempotency-Key) can't create two orders. Nullable column ->
        // Postgres allows multiple NULLs (non-checkout orders), only non-null keys must be unique.
        builder.HasIndex(o => o.IdempotencyKey).IsUnique();

        // Lines are an owned collection -> a child table keyed back to the order.
        builder.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("order_lines");
            line.WithOwner().HasForeignKey("OrderId");
            line.HasKey("Id");

            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.ProductName).HasMaxLength(StringLengths.Medium).IsRequired();
            line.Property(l => l.Size).HasMaxLength(StringLengths.Tiny).IsRequired();
            line.Property(l => l.Quantity).IsRequired();

            // Money is a value object -> mapped inline as owned columns on the line row (no separate table).
            line.OwnsOne(l => l.UnitPrice, price =>
            {
                price.Property(m => m.Amount).HasColumnName("unit_price_amount").HasPrecision(18, 2);
                price.Property(m => m.Currency).HasColumnName("unit_price_currency").HasMaxLength(StringLengths.Tiny);
            });
            line.Navigation(l => l.UnitPrice).IsRequired();

            line.Ignore(l => l.LineTotal);
        });

        builder.Metadata.FindNavigation(nameof(Order.Lines))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(o => o.Total);
    }
}
