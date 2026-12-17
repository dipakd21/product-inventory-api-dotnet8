namespace Application.DTOs.Items;

/// <summary>
/// Data transfer object representing an item belonging to a product.
/// </summary>
public record ItemDto
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public string? ProductName { get; init; }
    public int Quantity { get; init; }
}
