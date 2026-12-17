namespace Application.DTOs.Auth;

/// <summary>
/// Request payload for exchanging a refresh token for a new token pair.
/// </summary>
public record RefreshTokenRequestDto
{
    public string RefreshToken { get; init; } = string.Empty;
}
