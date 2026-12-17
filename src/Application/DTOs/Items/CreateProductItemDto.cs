namespace Application.DTOs.Items;

/// <summary>
/// Request payload for creating an item under a specific product route (/products/{productId}/items).
/// </summary>
public record CreateProductItemDto
{
    /// <summary>
    /// Gets or sets the item quantity (must be positive).
    /// </summary>
    public int Quantity { get; init; }
}
