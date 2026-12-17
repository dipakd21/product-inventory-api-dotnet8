namespace Application.DTOs.Products;

/// <summary>
/// Request payload for updating an existing product.
/// </summary>
public record UpdateProductDto
{
    /// <summary>
    /// Gets or sets the updated product name.
    /// </summary>
    public string ProductName { get; init; } = string.Empty;
}
