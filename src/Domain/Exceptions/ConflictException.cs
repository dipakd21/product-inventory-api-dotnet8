namespace Domain.Exceptions;

/// <summary>
/// Exception thrown when an operation conflicts with existing state (e.g., duplicate username or product).
/// </summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message, 409)
    {
    }
}
