namespace Application.DTOs.Auth;

/// <summary>
/// Request payload for revoking an active refresh token.
/// </summary>
public record RevokeTokenRequestDto
{
    public string RefreshToken { get; init; } = string.Empty;
}
