
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.DTOs;
using Shop.Api.Errors;
using Shop.Api.Extensions;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db)
    {
        _db = db;
    }

    // Отримання списку товарів
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetAll(
        [FromQuery] ProductQuery query,
        CancellationToken ct)
    {
        IQueryable<Product> products = _db.Products.AsNoTracking();

        // Фільтрація за категорією
        if (query.CategoryId.HasValue)
        {
            products = products.Where(
                p => p.CategoryId == query.CategoryId.Value);
        }

        // Пошук за назвою або артикулом
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();

            products = products.Where(p =>
                p.Name.ToLower().Contains(search) ||
                p.Sku.ToLower().Contains(search));
        }

        // Сортування
        products = (query.SortBy, query.Desc) switch
        {
            ("price", false) => products
                .OrderBy(p => p.Price)
                .ThenBy(p => p.Id),

            ("price", true) => products
                .OrderByDescending(p => p.Price)
                .ThenBy(p => p.Id),

            (_, true) => products
                .OrderByDescending(p => p.Name)
                .ThenBy(p => p.Id),

            _ => products
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
        };

        // Проєкція та пагінація
        return await products
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Category.Name,
                p.Sku,
                p.Name,
                p.Price,
                p.Stock))
            .ToPagedResultAsync(query, ct);
    }

    // Отримання товару за ID
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsDto>> GetById(
        int id, CancellationToken ct)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDetailsDto(
                p.Id,
                p.CategoryId,
                p.Category.Name,
                p.Sku,
                p.Name,
                p.Description,
                p.Price,
                p.Stock,
                p.IsActive))
            .FirstOrDefaultAsync(ct);

        return product
            ?? throw new NotFoundException("Товар", id);
    }

    // Створення товару
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDetailsDto>> Create(
        SaveProductDto dto, CancellationToken ct)
    {
        var category = await _db.Categories
            .FindAsync([dto.CategoryId], ct);

        if (category == null)
        {
            throw new NotFoundException(
                "Категорія", dto.CategoryId);
        }

        if (await _db.Products.AnyAsync(
            p => p.Sku == dto.Sku, ct))
        {
            throw new ConflictException(
                "Товар з таким артикулом вже існує.");
        }

        var product = new Product
        {
            CategoryId = dto.CategoryId,
            Category = category,
            Sku = dto.Sku,
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            Stock = dto.Stock,
            IsActive = dto.IsActive
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        var result = new ProductDetailsDto(
            product.Id,
            product.CategoryId,
            category.Name,
            product.Sku,
            product.Name,
            product.Description,
            product.Price,
            product.Stock,
            product.IsActive);

        return CreatedAtAction(
            nameof(GetById),
            new { id = product.Id },
            result);
    }

    // Редагування товару
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id, SaveProductDto dto, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);

        if (product == null)
            throw new NotFoundException("Товар", id);

        if (!await _db.Categories.AnyAsync(
            c => c.Id == dto.CategoryId, ct))
        {
            throw new NotFoundException(
                "Категорія", dto.CategoryId);
        }

        if (await _db.Products.AnyAsync(
            p => p.Sku == dto.Sku && p.Id != id, ct))
        {
            throw new ConflictException(
                "Товар з таким артикулом вже існує.");
        }

        product.CategoryId = dto.CategoryId;
        product.Sku = dto.Sku;
        product.Name = dto.Name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Видалення товару
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id, CancellationToken ct)
    {
        var product = await _db.Products.FindAsync([id], ct);

        if (product == null)
            throw new NotFoundException("Товар", id);

        if (await _db.OrderItems.AnyAsync(
            oi => oi.ProductId == id, ct))
        {
            throw new ConflictException(
                "Неможливо видалити товар, який є в замовленнях.");
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}