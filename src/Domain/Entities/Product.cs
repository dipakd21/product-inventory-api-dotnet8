using Domain.Events;

namespace Domain.Entities;

/// <summary>
/// Represents a product record mapped to [dbo].[Product].
/// </summary>
public class Product
{
    private readonly List<IDomainEvent> _domainEvents = new();

    /// <summary>
    /// Gets or sets the primary key identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the product name (up to 255 characters).
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the username or identifier of the user who created this product.
    /// </summary>
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC date and time when this product was created.
    /// </summary>
    public DateTime CreatedOn { get; set; }

    /// <summary>
    /// Gets or sets the username or identifier of the user who last modified this product.
    /// </summary>
    public string? ModifiedBy { get; set; }

    /// <summary>
    /// Gets or sets the UTC date and time when this product was last modified.
    /// </summary>
    public DateTime? ModifiedOn { get; set; }

    /// <summary>
    /// Gets or sets the inventory items associated with this product.
    /// </summary>
    public ICollection<Item> Items { get; set; } = new List<Item>();

    /// <summary>
    /// Gets the domain events queued on this entity instance.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Adds a domain event to the entity.
    /// </summary>
    public void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    /// <summary>
    /// Clears all queued domain events.
    /// </summary>
    public void ClearDomainEvents() => _domainEvents.Clear();
}
