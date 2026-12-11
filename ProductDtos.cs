
using System.ComponentModel.DataAnnotations;

namespace Shop.Api.DTOs;

public record ProductListItemDto(
    int Id,
    string CategoryName,
    string Sku,
    string Name,
    decimal Price,
    int Stock);

public record ProductDetailsDto(
    int Id,
    int CategoryId,
    string CategoryName,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    bool IsActive);

public class ProductQuery : PageQuery
{
    public int? CategoryId { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }

    [RegularExpression("^(name|price)$",
        ErrorMessage = "Сортування можливе за name або price.")]
    public string? SortBy { get; set; }

    public bool Desc { get; set; }
}
