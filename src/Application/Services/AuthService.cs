using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Application service managing user registration, JWT issuance, and refresh token rotation.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IDateTimeProvider dateTimeProvider,
        ILogger<AuthService> logger)
    {
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _unitOfWork.Users.ExistsByUsernameAsync(username, cancellationToken))
        {
            throw new ConflictException($"Username '{username}' is already taken.");
        }

        if (await _unitOfWork.Users.ExistsByEmailAsync(email, cancellationToken))
        {
            throw new ConflictException($"Email '{email}' is already registered.");
        }

        var user = new AppUser
        {
            Username = username,
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            Role = UserRole.User,
            IsActive = true,
            CreatedOn = _dateTimeProvider.UtcNow
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = await IssueTokenPairAsync(user, ipAddress, cancellationToken);

        _logger.LogInformation("Registered new user {Username} ({Role})", user.Username, user.Role);
        return response;
    }

    /// <inheritdoc />
    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var identifier = request.UsernameOrEmail.Trim();
        var user = await _unitOfWork.Users.GetByUsernameOrEmailAsync(identifier, cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for identifier {Identifier}", identifier);
            throw new UnauthorizedException("Invalid credentials.");
        }

        var response = await IssueTokenPairAsync(user, ipAddress, cancellationToken);

        _logger.LogInformation("User {Username} logged in successfully", user.Username);
        return response;
    }

    /// <inheritdoc />
    public async Task<AuthResponseDto> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var existingToken = await _unitOfWork.RefreshTokens.GetByTokenWithUserAsync(request.RefreshToken, cancellationToken)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        if (existingToken.User is null || !existingToken.User.IsActive)
        {
            throw new UnauthorizedException("User account is inactive or unavailable.");
        }

        if (existingToken.IsRevoked)
        {
            // Reuse of a revoked refresh token indicates possible token theft; revoke all active tokens for safety.
            _logger.LogWarning(
                "Detected reuse of revoked refresh token for user {UserId}. Revoking active sessions.",
                existingToken.UserId);
            await _unitOfWork.RefreshTokens.RevokeActiveTokensForUserAsync(existingToken.UserId, ipAddress, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token has been revoked. Please sign in again.");
        }

        if (existingToken.IsExpired)
        {
            throw new UnauthorizedException("Refresh token has expired. Please sign in again.");
        }

        var newRefreshToken = _tokenService.GenerateRefreshToken(existingToken.UserId, ipAddress);

        existingToken.RevokedAt = _dateTimeProvider.UtcNow;
        existingToken.RevokedByIp = ipAddress;
        existingToken.ReplacedByToken = newRefreshToken.Token;

        _unitOfWork.RefreshTokens.Update(existingToken);
        await _unitOfWork.RefreshTokens.AddAsync(newRefreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(existingToken.User);

        _logger.LogInformation("Rotated refresh token for user {Username}", existingToken.User.Username);

        return BuildAuthResponse(existingToken.User, accessToken, accessExpiresAt, newRefreshToken);
    }

    /// <inheritdoc />
    public async Task RevokeTokenAsync(
        RevokeTokenRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var existingToken = await _unitOfWork.RefreshTokens.GetByTokenWithUserAsync(request.RefreshToken, cancellationToken)
            ?? throw new NotFoundException("RefreshToken", "[redacted]");

        if (!existingToken.IsActive)
        {
            throw new UnauthorizedException("Refresh token is already inactive.");
        }

        existingToken.RevokedAt = _dateTimeProvider.UtcNow;
        existingToken.RevokedByIp = ipAddress;

        _unitOfWork.RefreshTokens.Update(existingToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Revoked refresh token for user {UserId}", existingToken.UserId);
    }

    private async Task<AuthResponseDto> IssueTokenPairAsync(
        AppUser user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var (accessToken, accessExpiresAt) = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken(user.Id, ipAddress);

        await _unitOfWork.RefreshTokens.AddAsync(refreshToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(user, accessToken, accessExpiresAt, refreshToken);
    }

    private static AuthResponseDto BuildAuthResponse(
        AppUser user,
        string accessToken,
        DateTime accessExpiresAt,
        RefreshToken refreshToken) => new()
    {
        AccessToken = accessToken,
        AccessTokenExpiresAtUtc = accessExpiresAt,
        RefreshToken = refreshToken.Token,
        RefreshTokenExpiresAtUtc = refreshToken.ExpiresAt,
        Username = user.Username,
        Email = user.Email,
        Role = user.Role.ToString()
    };
}
