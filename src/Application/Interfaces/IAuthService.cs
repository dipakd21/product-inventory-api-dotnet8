using Application.DTOs.Auth;

namespace Application.Interfaces;

/// <summary>
/// Service contract for user registration, login, refresh token rotation, and token revocation.
/// </summary>
public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(RevokeTokenRequestDto request, string? ipAddress, CancellationToken cancellationToken = default);
}
