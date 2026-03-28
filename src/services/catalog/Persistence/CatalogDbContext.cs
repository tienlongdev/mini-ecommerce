using CatalogService.Domain;
using CatalogService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Persistence;

public sealed class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfiguration(new ProductConfiguration());
}
