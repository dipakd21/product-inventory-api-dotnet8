using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Generates JWT access tokens and cryptographically secure refresh tokens.
/// </summary>
public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(AppUser user);
    RefreshToken GenerateRefreshToken(int userId, string? ipAddress);
}
