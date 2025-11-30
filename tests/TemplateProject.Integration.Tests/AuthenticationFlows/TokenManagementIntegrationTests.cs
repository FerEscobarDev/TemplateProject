using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Users.Login;
using TemplateProject.Application.Users.Logout;
using TemplateProject.Application.Users.RefreshToken;
using TemplateProject.Application.Users.Shared;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AuthenticationFlows;

/// <summary>
/// Integration tests for token management operations.
/// Tests refresh token functionality, logout, and token revocation.
/// </summary>
public class TokenManagementIntegrationTests : IntegrationTestBase
{
    public TokenManagementIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    #region Refresh Token Tests

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange - login to get initial tokens
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        var refreshCommand = new RefreshTokenCommand(
            RefreshToken: loginAuth!.RefreshToken
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();

        // New tokens should be different from original
        authResponse.AccessToken.Should().NotBe(loginAuth.AccessToken);
        authResponse.RefreshToken.Should().NotBe(loginAuth.RefreshToken);
    }

    [Fact]
    public async Task RefreshToken_WithInvalidToken_ShouldReturnBadRequest()
    {
        // Arrange
        var refreshCommand = new RefreshTokenCommand(
            RefreshToken: "invalid-refresh-token"
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RefreshToken_WithRevokedToken_ShouldReturnBadRequest()
    {
        // Arrange - login and then logout (revokes token)
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        // Logout to revoke the token
        var logoutCommand = new LogoutCommand(RefreshToken: loginAuth!.RefreshToken);
        await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Try to refresh with revoked token
        var refreshCommand = new RefreshTokenCommand(RefreshToken: loginAuth.RefreshToken);

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RefreshToken_ShouldRevokeOldTokenInDatabase()
    {
        // Arrange - login to get tokens
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        var refreshCommand = new RefreshTokenCommand(RefreshToken: loginAuth!.RefreshToken);

        // Act - refresh token
        await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert - old token should be revoked in database
        var oldTokenHash = CryptographyService.Hash(loginAuth.RefreshToken);
        var oldToken = await DbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == oldTokenHash);

        oldToken.Should().NotBeNull();
        oldToken!.Revoked.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshToken_ShouldCreateNewTokenInDatabase()
    {
        // Arrange - login to get tokens
        const string password = "SecurePassword123!";
        var user = await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        var initialTokenCount = await DbContext.RefreshTokens.CountAsync(rt => rt.UserId == user.Id);

        var refreshCommand = new RefreshTokenCommand(RefreshToken: loginAuth!.RefreshToken);

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert
        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        // Verify new token exists in database
        var newTokenHash = CryptographyService.Hash(authResponse!.RefreshToken);
        var newToken = await DbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == newTokenHash);

        newToken.Should().NotBeNull();
        newToken!.Revoked.Should().BeFalse();

        // Total token count should remain the same (1 revoked + 1 new)
        var finalTokenCount = await DbContext.RefreshTokens.CountAsync(rt => rt.UserId == user.Id);
        finalTokenCount.Should().Be(initialTokenCount + 1);
    }

    #endregion

    #region Logout Tests

    [Fact]
    public async Task Logout_WithValidToken_ShouldRevokeToken()
    {
        // Arrange - login to get tokens
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        var logoutCommand = new LogoutCommand(RefreshToken: loginAuth!.RefreshToken);

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify token is revoked in database
        var tokenHash = CryptographyService.Hash(loginAuth.RefreshToken);
        var token = await DbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

        token.Should().NotBeNull();
        token!.Revoked.Should().BeTrue();
    }

    [Fact]
    public async Task Logout_WithInvalidToken_ShouldReturnBadRequest()
    {
        // Arrange
        var logoutCommand = new LogoutCommand(RefreshToken: "invalid-token");

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Logout_WithAlreadyRevokedToken_ShouldReturnBadRequest()
    {
        // Arrange - login and logout once
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var loginCommand = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        var logoutCommand = new LogoutCommand(RefreshToken: loginAuth!.RefreshToken);
        await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Try to logout again with same token
        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Logout_ShouldNotAffectOtherUserSessions()
    {
        // Arrange - create two users and login both
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "user1@example.com", username: "user1", password: password, isEmailConfirmed: true);
        await SeedUserAsync(email: "user2@example.com", username: "user2", password: password, isEmailConfirmed: true);

        var loginCommand1 = new LoginUserCommand("user1@example.com", password, null, null);
        var loginResponse1 = await Client.PostAsJsonAsync("/api/auth/login", loginCommand1);
        var loginContent1 = await loginResponse1.Content.ReadAsStringAsync();
        var loginAuth1 = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent1, JsonOptions);

        var loginCommand2 = new LoginUserCommand("user2@example.com", password, null, null);
        var loginResponse2 = await Client.PostAsJsonAsync("/api/auth/login", loginCommand2);
        var loginContent2 = await loginResponse2.Content.ReadAsStringAsync();
        var loginAuth2 = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent2, JsonOptions);

        // Logout user1
        var logoutCommand = new LogoutCommand(RefreshToken: loginAuth1!.RefreshToken);
        await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);

        // Act - try to refresh user2's token (should still work)
        var refreshCommand = new RefreshTokenCommand(RefreshToken: loginAuth2!.RefreshToken);
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);

        // Assert - user2's token should still be valid
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region Combined Workflow Tests

    [Fact]
    public async Task CompleteAuthenticationFlow_LoginRefreshLogout_ShouldWorkCorrectly()
    {
        // Arrange
        const string password = "SecurePassword123!";
        var user = await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        // 1. Login
        var loginCommand = new LoginUserCommand("test@example.com", password, null, null);
        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginAuth = JsonSerializer.Deserialize<AuthenticationResponse>(loginContent, JsonOptions);

        // 2. Refresh token
        var refreshCommand = new RefreshTokenCommand(loginAuth!.RefreshToken);
        var refreshResponse = await Client.PostAsJsonAsync("/api/auth/refresh", refreshCommand);
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshContent = await refreshResponse.Content.ReadAsStringAsync();
        var refreshAuth = JsonSerializer.Deserialize<AuthenticationResponse>(refreshContent, JsonOptions);

        // 3. Logout with new token
        var logoutCommand = new LogoutCommand(refreshAuth!.RefreshToken);
        var logoutResponse = await Client.PostAsJsonAsync("/api/auth/logout", logoutCommand);
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // 4. Verify final state - should have 2 tokens (both revoked)
        var revokedTokenCount = await DbContext.RefreshTokens
            .CountAsync(rt => rt.UserId == user.Id && rt.Revoked);

        revokedTokenCount.Should().Be(2);
    }

    #endregion
}
