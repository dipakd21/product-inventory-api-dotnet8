using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Refresh token repository contract for token rotation and revocation.
/// </summary>
public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenWithUserAsync(string token, CancellationToken cancellationToken = default);
    Task RevokeActiveTokensForUserAsync(int userId, string? ipAddress, CancellationToken cancellationToken = default);
}
