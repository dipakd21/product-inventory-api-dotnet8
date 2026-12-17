namespace Application.DTOs.Auth;

/// <summary>
/// Request payload for registering a new user account.
/// </summary>
public record RegisterRequestDto
{
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}
