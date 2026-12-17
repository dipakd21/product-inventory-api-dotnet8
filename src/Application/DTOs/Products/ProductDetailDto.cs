using Application.DTOs.Items;

namespace Application.DTOs.Products;

/// <summary>
/// Detailed product representation including its associated inventory items.
/// </summary>
public record ProductDetailDto
{
    public int Id { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedOn { get; init; }
    public string? ModifiedBy { get; init; }
    public DateTime? ModifiedOn { get; init; }
    public IReadOnlyList<ItemDto> Items { get; init; } = Array.Empty<ItemDto>();
}
