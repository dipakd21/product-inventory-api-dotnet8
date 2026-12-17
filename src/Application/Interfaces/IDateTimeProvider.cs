namespace Application.Interfaces;

/// <summary>
/// Provides the current UTC date and time for testable auditing and token lifetimes.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
