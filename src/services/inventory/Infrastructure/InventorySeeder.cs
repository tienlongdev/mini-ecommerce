using InventoryService.Domain;
using InventoryService.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Infrastructure;

internal static class InventorySeeder
{
    public static async Task SeedAsync(InventoryDbContext db)
    {
        if (await db.InventoryProducts.AnyAsync())
            return;

        // Product IDs are intentionally fixed so the Catalog seeder and Inventory
        // seeder can be cross-referenced in demo/test scenarios without a real join.
        var products = new[]
        {
            InventoryProduct.Create(Guid.Parse("00000000-0000-0000-0000-000000000001"), "SKU-001", 100),
            InventoryProduct.Create(Guid.Parse("00000000-0000-0000-0000-000000000002"), "SKU-002", 50),
            InventoryProduct.Create(Guid.Parse("00000000-0000-0000-0000-000000000003"), "SKU-003", 200),
            InventoryProduct.Create(Guid.Parse("00000000-0000-0000-0000-000000000004"), "SKU-004", 75),
            InventoryProduct.Create(Guid.Parse("00000000-0000-0000-0000-000000000005"), "SKU-005", 30),
        };

        db.InventoryProducts.AddRange(products);
        await db.SaveChangesAsync();
    }
}
