namespace Domain.Exceptions;

/// <summary>
/// Exception thrown when authentication fails or a token is invalid/expired.
/// </summary>
public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message)
        : base(message, 401)
    {
    }
}
