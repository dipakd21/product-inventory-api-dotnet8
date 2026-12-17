namespace Domain.Entities;

/// <summary>
/// Represents an inventory item record mapped to [dbo].[Item], linked to a <see cref="Product"/>.
/// </summary>
public class Item
{
    /// <summary>
    /// Gets or sets the primary key identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the foreign key referencing <see cref="Product.Id"/>.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the item quantity.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the navigation reference to the parent <see cref="Product"/>.
    /// </summary>
    public Product? Product { get; set; }
}
