using CatalogService.Domain;
using CatalogService.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly CatalogDbContext _db;

    public ProductsController(CatalogDbContext db) => _db = db;

    /// <summary>Creates a new product.</summary>
    [HttpPost]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateProduct(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = Product.Create(request.Sku, request.Name, request.Description, request.Price);
        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, ToResponse(product));
    }

    /// <summary>Gets a product by id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        var product = await _db.Products.FindAsync([id], cancellationToken);
        if (product is null)
            return NotFound();

        return Ok(ToResponse(product));
    }

    /// <summary>Lists all products.</summary>
    [HttpGet]
    [ProducesResponseType<List<ProductResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListProducts(CancellationToken cancellationToken)
    {
        var products = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => ToResponse(p))
            .ToListAsync(cancellationToken);

        return Ok(products);
    }

    private static ProductResponse ToResponse(Product p)
        => new(p.Id, p.Sku, p.Name, p.Description, p.Price, p.CreatedAtUtc);
}

// ── DTOs ────────────────────────────────────────────────────────────────────

public record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    decimal Price);

public record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    DateTime CreatedAtUtc);
