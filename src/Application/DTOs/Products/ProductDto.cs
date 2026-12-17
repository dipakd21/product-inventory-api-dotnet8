namespace Application.DTOs.Products;

/// <summary>
/// Data transfer object representing a product summary.
/// </summary>
public record ProductDto
{
    public int Id { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedOn { get; init; }
    public string? ModifiedBy { get; init; }
    public DateTime? ModifiedOn { get; init; }
    public int ItemCount { get; init; }
    public int TotalQuantity { get; init; }
}
