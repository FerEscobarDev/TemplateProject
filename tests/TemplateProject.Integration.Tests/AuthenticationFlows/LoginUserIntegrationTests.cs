using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Users.Login;
using TemplateProject.Application.Users.Shared;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AuthenticationFlows;

/// <summary>
/// Integration tests for user login workflow.
/// Tests authentication, JWT token generation, refresh token creation, and security validations.
/// </summary>
public class LoginUserIntegrationTests : IntegrationTestBase
{
    public LoginUserIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Login_WithValidEmailAndPassword_ShouldReturnTokens()
    {
        // Arrange - create confirmed user
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();
        authResponse.ExpiresIn.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Login_WithValidUsernameAndPassword_ShouldReturnTokens()
    {
        // Arrange - create confirmed user
        const string password = "SecurePassword123!";
        await SeedUserAsync(username: "testuser", password: password, isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "testuser",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        authResponse.Should().NotBeNull();
        authResponse!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.RefreshToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldReturnUnauthorized()
    {
        // Arrange
        await SeedUserAsync(email: "test@example.com", password: "CorrectPassword123!", isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: "WrongPassword123!",
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ShouldReturnBadRequest()
    {
        // Arrange
        var command = new LoginUserCommand(
            EmailOrUsername: "nonexistent@example.com",
            Password: "Password123!",
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithUnconfirmedEmail_ShouldReturnBadRequest()
    {
        // Arrange - create user with unconfirmed email
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: false);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var content = await response.Content.ReadAsStringAsync();
        (content.Contains("email") || content.Contains("confirm")).Should().BeTrue();
    }

    [Fact]
    public async Task Login_WithInactiveUser_ShouldReturnBadRequest()
    {
        // Arrange - create inactive user
        const string password = "SecurePassword123!";
        await SeedUserAsync(
            email: "test@example.com",
            password: password,
            isEmailConfirmed: true,
            isActive: false
        );

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ShouldCreateRefreshTokenInDatabase()
    {
        // Arrange
        const string password = "SecurePassword123!";
        var user = await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        // Verify refresh token exists in database
        var refreshTokenHash = CryptographyService.Hash(authResponse!.RefreshToken);
        var refreshToken = await DbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == refreshTokenHash);

        refreshToken.Should().NotBeNull();
        refreshToken!.UserId.Should().Be(user.Id);
        refreshToken.Revoked.Should().BeFalse();
        refreshToken.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WithCaseInsensitiveEmail_ShouldSucceed()
    {
        // Arrange - create user with lowercase email
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        // Try to login with uppercase email
        var command = new LoginUserCommand(
            EmailOrUsername: "TEST@EXAMPLE.COM",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_MultipleTimes_ShouldCreateMultipleRefreshTokens()
    {
        // Arrange
        const string password = "SecurePassword123!";
        var user = await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act - login twice
        await Client.PostAsJsonAsync("/api/auth/login", command);
        await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert - should have 2 refresh tokens
        var refreshTokenCount = await DbContext.RefreshTokens
            .CountAsync(rt => rt.UserId == user.Id && !rt.Revoked);

        refreshTokenCount.Should().Be(2);
    }

    [Fact]
    public async Task Login_ShouldReturnValidJwtToken()
    {
        // Arrange
        const string password = "SecurePassword123!";
        await SeedUserAsync(email: "test@example.com", password: password, isEmailConfirmed: true);

        var command = new LoginUserCommand(
            EmailOrUsername: "test@example.com",
            Password: password,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthenticationResponse>(content, JsonOptions);

        // JWT token should have 3 parts separated by dots
        var tokenParts = authResponse!.AccessToken.Split('.');
        tokenParts.Should().HaveCount(3);
    }
}
