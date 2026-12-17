namespace Domain.Events;

/// <summary>
/// Marker interface for domain events raised by domain entities or application workflows.
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Gets the UTC timestamp when the domain event occurred.
    /// </summary>
    DateTime OccurredOnUtc { get; }
}
