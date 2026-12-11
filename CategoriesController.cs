
using Shop.Api.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.DTOs;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CategoriesController(AppDbContext db)
    {
        _db = db;
    }

    // Отримання всіх категорій
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description
            })
            .ToListAsync();

        return Ok(categories);
    }

    // Отримання категорії за ID
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await _db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description
            })
            .FirstOrDefaultAsync();

        if (category == null)
            throw new NotFoundException("Категорія", id);

        return Ok(category);
    }

    // Отримання товарів конкретної категорії
    [HttpGet("{id:int}/products")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ProductDto>>> GetProducts(int id)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == id))
            throw new NotFoundException("Категорія", id);

        var products = await _db.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == id)
            .OrderBy(p => p.Price)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name,
                Sku = p.Sku,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                IsActive = p.IsActive
            })
            .ToListAsync();

        return Ok(products);
    }

    // Створення категорії
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Create(
        SaveCategoryDto dto)
    {
        var name = dto.Name.Trim();

        if (await _db.Categories.AnyAsync(c => c.Name == name))
            throw new ConflictException(
                "Категорія з такою назвою вже існує.");

        var category = new Category
        {
            Name = name,
            Description = dto.Description
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        var result = new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        };

        return CreatedAtAction(
            nameof(GetById),
            new { id = category.Id },
            result);
    }

    // Редагування категорії
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id, SaveCategoryDto dto)
    {
        var category = await _db.Categories.FindAsync(id);

        if (category == null)
            throw new NotFoundException("Категорія", id);

        var name = dto.Name.Trim();

        if (await _db.Categories.AnyAsync(
            c => c.Name == name && c.Id != id))
        {
            throw new ConflictException(
                "Категорія з такою назвою вже існує.");
        }

        category.Name = name;
        category.Description = dto.Description;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    // Видалення категорії
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);

        if (category == null)
            throw new NotFoundException("Категорія", id);

        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            throw new ConflictException(
                "Неможливо видалити категорію, яка містить товари.");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}