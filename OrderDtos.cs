
using System.ComponentModel.DataAnnotations;
using Shop.DAL.Entities;

namespace Shop.Api.DTOs;

// Параметри списку замовлень
public class OrderQuery : PageQuery
{
    public OrderStatus? Status { get; set; }

    public int? CustomerId { get; set; }

    public bool Desc { get; set; } = true;
}

// Скорочена інформація про замовлення
public record OrderListItemDto(
    int Id,
    int CustomerId,
    string CustomerName,
    DateTime CreatedAt,
    OrderStatus Status,
    int ItemsCount,
    decimal Total);

// Інформація про позицію замовлення
public record OrderItemDto(
    int Id,
    int ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

// Детальна інформація про замовлення
public record OrderDetailsDto(
    int Id,
    int CustomerId,
    string CustomerName,
    DateTime CreatedAt,
    OrderStatus Status,
    List<OrderItemDto> Items,
    decimal Total);

// Створення замовлення
public class CreateOrderDto
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Некоректний ідентифікатор клієнта.")]
    public int CustomerId { get; set; }
}

// Додавання позиції замовлення
public class AddOrderItemDto
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Некоректний ідентифікатор товару.")]
    public int ProductId { get; set; }

    [Range(1, 100,
        ErrorMessage = "Кількість має бути від 1 до 100.")]
    public int Quantity { get; set; }
}

// Редагування позиції замовлення
public class UpdateOrderItemDto
{
    [Range(1, 100,
        ErrorMessage = "Кількість має бути від 1 до 100.")]
    public int Quantity { get; set; }
}
