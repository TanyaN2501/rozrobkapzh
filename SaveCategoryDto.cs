
using System.ComponentModel.DataAnnotations;

namespace Shop.Api.DTOs;

public class SaveCategoryDto
{
    [Required(ErrorMessage = "Назва категорії обов'язкова.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Назва категорії має містити від 2 до 100 символів.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500,
        ErrorMessage = "Опис не може перевищувати 500 символів.")]
    public string? Description { get; set; }
}
