namespace Domain.Events;

/// <summary>
/// Domain event raised when a new <see cref="Entities.Product"/> is created.
/// </summary>
public sealed record ProductCreatedEvent(int ProductId, string ProductName, string CreatedBy) : IDomainEvent
{
    /// <inheritdoc />
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}
