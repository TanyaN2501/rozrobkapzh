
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
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    // Отримання списку замовлень
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll(
        [FromQuery] OrderQuery query,
        CancellationToken ct)
    {
        IQueryable<Order> orders = _db.Orders.AsNoTracking();

        if (query.Status.HasValue)
        {
            orders = orders.Where(
                o => o.Status == query.Status.Value);
        }

        if (query.CustomerId.HasValue)
        {
            orders = orders.Where(
                o => o.CustomerId == query.CustomerId.Value);
        }

        orders = query.Desc
            ? orders.OrderByDescending(o => o.CreatedAt)
                .ThenBy(o => o.Id)
            : orders.OrderBy(o => o.CreatedAt)
                .ThenBy(o => o.Id);

        return await orders
            .Select(o => new OrderListItemDto(
                o.Id,
                o.CustomerId,
                o.Customer.FullName,
                o.CreatedAt,
                o.Status,
                o.Items.Count,
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .ToPagedResultAsync(query, ct);
    }

    // Отримання деталей замовлення
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(
        int id, CancellationToken ct)
    {
        return await GetDetailsAsync(id, ct);
    }

    // Створення замовлення
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> Create(
        CreateOrderDto dto, CancellationToken ct)
    {
        var customer = await _db.Customers
            .FindAsync([dto.CustomerId], ct);

        if (customer == null)
            throw new NotFoundException("Клієнт", dto.CustomerId);

        var order = new Order
        {
            CustomerId = dto.CustomerId,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.New
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        var result = await GetDetailsAsync(order.Id, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            result);
    }

    // Додавання позиції замовлення
    [HttpPost("{id:int}/items")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderItemDto>> AddItem(
        int id, AddOrderItemDto dto, CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        EnsureNew(order);

        var product = await _db.Products
            .FindAsync([dto.ProductId], ct);

        if (product == null)
            throw new NotFoundException("Товар", dto.ProductId);

        // Перевірка повторного додавання товару
        if (await _db.OrderItems.AnyAsync(
            i => i.OrderId == id &&
                 i.ProductId == dto.ProductId, ct))
        {
            throw new ConflictException(
                "Цей товар вже є в замовленні.");
        }

        var item = new OrderItem
        {
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = dto.Quantity,
            UnitPrice = product.Price
        };

        _db.OrderItems.Add(item);
        await _db.SaveChangesAsync(ct);

        var result = new OrderItemDto(
            item.Id,
            item.ProductId,
            product.Name,
            item.Quantity,
            item.UnitPrice,
            item.Quantity * item.UnitPrice);

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            result);
    }

    // Зміна кількості товару
    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(
        int id,
        int lineId,
        UpdateOrderItemDto dto,
        CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        EnsureNew(order);

        var item = await _db.OrderItems
            .FirstOrDefaultAsync(
                i => i.OrderId == id && i.Id == lineId, ct);

        if (item == null)
            throw new NotFoundException("Позиція замовлення", lineId);

        item.Quantity = dto.Quantity;

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Видалення позиції замовлення
    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(
        int id, int lineId, CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        EnsureNew(order);

        var item = await _db.OrderItems
            .FirstOrDefaultAsync(
                i => i.OrderId == id && i.Id == lineId, ct);

        if (item == null)
            throw new NotFoundException("Позиція замовлення", lineId);

        _db.OrderItems.Remove(item);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Підтвердження замовлення
    [HttpPost("{id:int}/confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(
        int id, CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        if (order.Status != OrderStatus.New)
        {
            throw new ConflictException(
                "Підтвердити можна лише нове замовлення.");
        }

        order.Status = OrderStatus.Confirmed;

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Відправлення замовлення
    [HttpPost("{id:int}/ship")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Ship(
        int id, CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        if (order.Status != OrderStatus.Confirmed)
        {
            throw new ConflictException(
                "Відправити можна лише підтверджене замовлення.");
        }

        order.Status = OrderStatus.Shipped;

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Скасування замовлення
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        int id, CancellationToken ct)
    {
        var order = await GetOrderAsync(id, ct);

        if (order.Status != OrderStatus.New &&
            order.Status != OrderStatus.Confirmed)
        {
            throw new ConflictException(
                "Скасувати можна лише нове або підтверджене замовлення.");
        }

        order.Status = OrderStatus.Cancelled;

        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // Пошук замовлення
    private async Task<Order> GetOrderAsync(
        int id, CancellationToken ct)
    {
        var order = await _db.Orders.FindAsync([id], ct);

        return order
            ?? throw new NotFoundException("Замовлення", id);
    }

    // Перевірка можливості редагування позицій
    private static void EnsureNew(Order order)
    {
        if (order.Status != OrderStatus.New)
        {
            throw new ConflictException(
                "Редагувати позиції можна лише в новому замовленні.");
        }
    }

    // Формування детальної інформації
    private async Task<OrderDetailsDto> GetDetailsAsync(
        int id, CancellationToken ct)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id,
                o.CustomerId,
                o.Customer.FullName,
                o.CreatedAt,
                o.Status,
                o.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(
                        i.Id,
                        i.ProductId,
                        i.Product.Name,
                        i.Quantity,
                        i.UnitPrice,
                        i.Quantity * i.UnitPrice))
                    .ToList(),
                o.Items.Sum(i => i.Quantity * i.UnitPrice)))
            .FirstOrDefaultAsync(ct);

        return order
            ?? throw new NotFoundException("Замовлення", id);
    }
}