namespace Domain.Exceptions;

/// <summary>
/// Base class for domain-level exceptions that map cleanly to HTTP error responses.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message, int statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// Gets the HTTP status code associated with this exception.
    /// </summary>
    public int StatusCode { get; }
}
