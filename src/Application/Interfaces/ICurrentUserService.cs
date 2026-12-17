namespace Application.Interfaces;

/// <summary>
/// Provides information about the currently authenticated user for auditing.
/// </summary>
public interface ICurrentUserService
{
    string Username { get; }
    string? UserId { get; }
    bool IsAuthenticated { get; }
}
