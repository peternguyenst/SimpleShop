using Catalog.Domain.Entities;
using Catalog.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Catalog.Infrastructure.Persistence;

/// <summary>Applies migrations and seeds a starter clothing catalog (dev convenience).</summary>
public static class CatalogDbSeeder
{
    public static async Task MigrateAndSeedAsync(CatalogDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        if (await db.Products.AnyAsync(ct))
        {
            logger.LogInformation("Catalog already seeded; skipping.");
            return;
        }

        var apparel = new[]
        {
            Product.Create("Classic Cotton Tee", "Soft everyday crew-neck t-shirt.", "Tops", Money.Of(19.90m), new[] { "S", "M", "L", "XL" }),
            Product.Create("Slim Fit Jeans", "Stretch denim, mid-rise.", "Bottoms", Money.Of(59.00m), new[] { "28", "30", "32", "34" }),
            Product.Create("Hooded Sweatshirt", "Fleece-lined pullover hoodie.", "Outerwear", Money.Of(45.00m), new[] { "S", "M", "L", "XL" }),
            Product.Create("Linen Shirt", "Breathable button-down for summer.", "Tops", Money.Of(39.00m), new[] { "S", "M", "L" }),
            Product.Create("Chino Shorts", "Flat-front cotton shorts.", "Bottoms", Money.Of(29.90m), new[] { "30", "32", "34", "36" }),
            Product.Create("Wool Overcoat", "Tailored long coat for winter.", "Outerwear", Money.Of(149.00m), new[] { "M", "L", "XL" }),
            Product.Create("Graphic Tee", "Printed soft-cotton t-shirt.", "Tops", Money.Of(24.00m), new[] { "S", "M", "L", "XL" }),
            Product.Create("Jogger Pants", "Tapered fleece joggers.", "Bottoms", Money.Of(42.00m), new[] { "S", "M", "L", "XL" }),
            Product.Create("Denim Jacket", "Classic trucker jacket.", "Outerwear", Money.Of(79.00m), new[] { "S", "M", "L", "XL" }),
            Product.Create("Polo Shirt", "Pique-knit short-sleeve polo.", "Tops", Money.Of(34.00m), new[] { "S", "M", "L", "XL" }),
        };

        await db.Products.AddRangeAsync(apparel, ct);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded {Count} products into the catalog.", apparel.Length);
    }
}
