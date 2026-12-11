
using System.ComponentModel.DataAnnotations;

namespace Shop.Api.DTOs;

public class PageQuery
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Номер сторінки має бути не меншим за 1.")]
    public int Page { get; set; } = 1;

    [Range(1, 50,
        ErrorMessage = "Розмір сторінки має бути від 1 до 50.")]
    public int PageSize { get; set; } = 10;
}

public record PagedResult<T>(
    List<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize);
}
