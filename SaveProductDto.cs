
using System.ComponentModel.DataAnnotations;

namespace Shop.Api.DTOs;

public class SaveProductDto
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Некоректний ідентифікатор категорії.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Артикул обов'язковий.")]
    [RegularExpression("^[A-Z0-9-]{3,20}$",
        ErrorMessage = "Артикул має містити від 3 до 20 символів: великі латинські літери, цифри або дефіс.")]
    public string Sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Назва товару має містити від 2 до 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000,
        ErrorMessage = "Опис не може перевищувати 1000 символів.")]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        MinimumIsExclusive = true,
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Ціна має бути більшою за 0.")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "Залишок не може бути від'ємним.")]
    public int Stock { get; set; }

    public bool IsActive { get; set; } = true;
}
