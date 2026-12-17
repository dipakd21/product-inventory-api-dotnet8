using Application.DTOs.Auth;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Application.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepoMock;
    private readonly Mock<IPasswordHasher> _passwordHasherMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly Mock<IDateTimeProvider> _dateTimeMock;
    private readonly AuthService _sut;
    private readonly DateTime _now = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    public AuthServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _userRepoMock = new Mock<IUserRepository>();
        _refreshTokenRepoMock = new Mock<IRefreshTokenRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher>();
        _tokenServiceMock = new Mock<ITokenService>();
        _dateTimeMock = new Mock<IDateTimeProvider>();

        _unitOfWorkMock.SetupGet(u => u.Users).Returns(_userRepoMock.Object);
        _unitOfWorkMock.SetupGet(u => u.RefreshTokens).Returns(_refreshTokenRepoMock.Object);
        _dateTimeMock.SetupGet(d => d.UtcNow).Returns(_now);

        _sut = new AuthService(
            _unitOfWorkMock.Object,
            _passwordHasherMock.Object,
            _tokenServiceMock.Object,
            _dateTimeMock.Object,
            Mock.Of<ILogger<AuthService>>());
    }

    [Fact]
    public async Task RegisterAsync_WhenUnique_ShouldCreateUserAndIssueTokens()
    {
        _userRepoMock.Setup(r => r.ExistsByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("alice@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _passwordHasherMock.Setup(p => p.HashPassword("Password123")).Returns("hashed-pw");
        _userRepoMock
            .Setup(r => r.AddAsync(It.IsAny<AppUser>(), It.IsAny<CancellationToken>()))
            .Callback<AppUser, CancellationToken>((u, _) => u.Id = 10)
            .Returns(Task.CompletedTask);
        _tokenServiceMock
            .Setup(t => t.GenerateAccessToken(It.IsAny<AppUser>()))
            .Returns(("jwt-token", _now.AddMinutes(15)));
        _tokenServiceMock
            .Setup(t => t.GenerateRefreshToken(10, "127.0.0.1"))
            .Returns(new RefreshToken { Token = "refresh-1", UserId = 10, ExpiresAt = _now.AddDays(7) });

        var result = await _sut.RegisterAsync(new RegisterRequestDto
        {
            Username = "alice",
            Email = "ALICE@example.com",
            Password = "Password123"
        }, "127.0.0.1");

        result.AccessToken.Should().Be("jwt-token");
        result.RefreshToken.Should().Be("refresh-1");
        result.Email.Should().Be("alice@example.com");
        result.Role.Should().Be("User");
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordInvalid_ShouldThrowUnauthorizedException()
    {
        var user = new AppUser
        {
            Id = 1,
            Username = "admin",
            PasswordHash = "hash",
            IsActive = true,
            Role = UserRole.Admin
        };

        _userRepoMock.Setup(r => r.GetByUsernameOrEmailAsync("admin", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasherMock.Setup(p => p.VerifyPassword("wrong", "hash")).Returns(false);

        Func<Task> act = () => _sut.LoginAsync(new LoginRequestDto
        {
            UsernameOrEmail = "admin",
            Password = "wrong"
        }, null);

        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenActive_ShouldRotateRefreshToken()
    {
        var user = new AppUser { Id = 1, Username = "admin", Email = "admin@test.local", IsActive = true, Role = UserRole.Admin };
        var existingToken = new RefreshToken
        {
            Id = 5,
            Token = "old-token",
            UserId = 1,
            User = user,
            CreatedOn = _now.AddDays(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(5)
        };
        var replacement = new RefreshToken
        {
            Token = "new-token",
            UserId = 1,
            CreatedOn = _now,
            ExpiresAt = _now.AddDays(7)
        };

        _refreshTokenRepoMock
            .Setup(r => r.GetByTokenWithUserAsync("old-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingToken);
        _tokenServiceMock.Setup(t => t.GenerateRefreshToken(1, "127.0.0.1")).Returns(replacement);
        _tokenServiceMock.Setup(t => t.GenerateAccessToken(user)).Returns(("new-jwt", _now.AddMinutes(15)));

        var result = await _sut.RefreshTokenAsync(new RefreshTokenRequestDto { RefreshToken = "old-token" }, "127.0.0.1");

        existingToken.RevokedAt.Should().Be(_now);
        existingToken.ReplacedByToken.Should().Be("new-token");
        result.AccessToken.Should().Be("new-jwt");
        result.RefreshToken.Should().Be("new-token");
    }

    [Fact]
    public async Task RefreshTokenAsync_WhenRevokedTokenReused_ShouldRevokeAllUserTokensAndThrow()
    {
        var user = new AppUser { Id = 1, Username = "admin", IsActive = true };
        var revokedToken = new RefreshToken
        {
            Id = 5,
            Token = "stolen-token",
            UserId = 1,
            User = user,
            RevokedAt = _now.AddMinutes(-5),
            ExpiresAt = DateTime.UtcNow.AddDays(5)
        };

        _refreshTokenRepoMock
            .Setup(r => r.GetByTokenWithUserAsync("stolen-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedToken);

        Func<Task> act = () => _sut.RefreshTokenAsync(new RefreshTokenRequestDto { RefreshToken = "stolen-token" }, "10.0.0.5");

        await act.Should().ThrowAsync<UnauthorizedException>();
        _refreshTokenRepoMock.Verify(
            r => r.RevokeActiveTokensForUserAsync(1, "10.0.0.5", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
