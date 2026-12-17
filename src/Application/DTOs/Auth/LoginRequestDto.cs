namespace Application.DTOs.Auth;

/// <summary>
/// Request payload for authenticating a user with username/email and password.
/// </summary>
public record LoginRequestDto
{
    public string UsernameOrEmail { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}
