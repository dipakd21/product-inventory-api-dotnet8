using Application.DTOs.Items;

namespace Application.DTOs.Products;

/// <summary>
/// Request payload for creating a new product, optionally with initial inventory items.
/// </summary>
public record CreateProductDto
{
    /// <summary>
    /// Gets or sets the name of the product.
    /// </summary>
    public string ProductName { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets optional initial items to attach to the new product.
    /// </summary>
    public IReadOnlyList<CreateProductItemDto>? Items { get; init; }
}
