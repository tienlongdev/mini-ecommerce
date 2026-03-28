using CatalogService.Domain;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure;

internal static class CatalogSeeder
{
    public static async Task SeedAsync(CatalogDbContext db)
    {
        if (await db.Products.AnyAsync())
            return;

        var products = new[]
        {
            Product.Create("SKU-001", "Wireless Headphones",  "Noise-cancelling over-ear headphones",  79.99m),
            Product.Create("SKU-002", "Mechanical Keyboard",  "TKL layout with RGB backlight",         49.99m),
            Product.Create("SKU-003", "USB-C Hub",            "7-in-1 multiport adapter",              29.99m),
            Product.Create("SKU-004", "Laptop Stand",         "Adjustable aluminium stand",            39.99m),
            Product.Create("SKU-005", "Webcam HD 1080p",      "Built-in microphone, auto-focus",       59.99m),
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
    }
}
