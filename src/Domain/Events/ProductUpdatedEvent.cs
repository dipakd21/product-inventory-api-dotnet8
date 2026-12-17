namespace Domain.Events;

/// <summary>
/// Domain event raised when an existing <see cref="Entities.Product"/> is updated.
/// </summary>
public sealed record ProductUpdatedEvent(int ProductId, string ProductName, string ModifiedBy) : IDomainEvent
{
    /// <inheritdoc />
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}
