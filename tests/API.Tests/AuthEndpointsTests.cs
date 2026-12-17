using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs.Auth;
using FluentAssertions;
using Xunit;

namespace API.Tests;

public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AuthFlow_RegisterLoginRefreshAndRevoke_ShouldWorkEndToEnd()
    {
        var username = $"user_{Guid.NewGuid():N}"[..16];
        var email = $"{username}@example.com";

        // 1. Register
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequestDto
        {
            Username = username,
            Email = email,
            Password = "Password123!"
        });
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var registerBody = await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        registerBody.Should().NotBeNull();
        registerBody!.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        registerBody.Data.RefreshToken.Should().NotBeNullOrWhiteSpace();

        // 2. Login
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            UsernameOrEmail = username,
            Password = "Password123!"
        });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var firstRefreshToken = loginBody!.Data!.RefreshToken;

        // 3. Refresh token rotation
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequestDto
        {
            RefreshToken = firstRefreshToken
        });
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshBody = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        var rotatedRefreshToken = refreshBody!.Data!.RefreshToken;
        rotatedRefreshToken.Should().NotBe(firstRefreshToken);

        // 4. Reusing old refresh token must fail (401) and revoke active session
        var reuseResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequestDto
        {
            RefreshToken = firstRefreshToken
        });
        reuseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 5. Login again and revoke cleanly
        var loginAgain = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequestDto
        {
            UsernameOrEmail = username,
            Password = "Password123!"
        });
        var loginAgainBody = await loginAgain.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginAgainBody!.Data!.AccessToken);

        var revokeResponse = await _client.PostAsJsonAsync("/api/v1/auth/revoke", new RevokeTokenRequestDto
        {
            RefreshToken = loginAgainBody.Data.RefreshToken
        });
        revokeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
