namespace Domain.Exceptions;

/// <summary>
/// Exception thrown when a requested resource cannot be found.
/// </summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string resourceName, object key)
        : base($"{resourceName} with identifier '{key}' was not found.", 404)
    {
    }

    public NotFoundException(string message)
        : base(message, 404)
    {
    }
}
