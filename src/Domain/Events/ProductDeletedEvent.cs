namespace Domain.Events;

/// <summary>
/// Domain event raised when a <see cref="Entities.Product"/> is deleted.
/// </summary>
public sealed record ProductDeletedEvent(int ProductId, string DeletedBy) : IDomainEvent
{
    /// <inheritdoc />
    public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;
}
