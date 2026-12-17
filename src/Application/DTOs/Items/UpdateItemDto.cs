namespace Application.DTOs.Items;

/// <summary>
/// Request payload for updating an existing item.
/// </summary>
public record UpdateItemDto
{
    /// <summary>
    /// Gets or sets the parent product identifier.
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// Gets or sets the updated quantity (must be positive).
    /// </summary>
    public int Quantity { get; init; }
}
