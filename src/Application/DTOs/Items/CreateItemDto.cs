namespace Application.DTOs.Items;

/// <summary>
/// Request payload for creating a new item via the standalone items endpoint.
/// </summary>
public record CreateItemDto
{
    /// <summary>
    /// Gets or sets the parent product identifier.
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// Gets or sets the item quantity (must be positive).
    /// </summary>
    public int Quantity { get; init; }
}
