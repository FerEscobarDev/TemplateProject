using System.Net;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Users.ForgotPassword;
using TemplateProject.Application.Users.Login;
using TemplateProject.Application.Users.ResetPassword;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AuthenticationFlows;

/// <summary>
/// Integration tests for password reset workflow.
/// Tests forgot password, JWT-based reset token generation/validation, password update, and security validations.
/// </summary>
public class PasswordResetFlowIntegrationTests : IntegrationTestBase
{
    public PasswordResetFlowIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ForgotPassword_WithValidEmail_ShouldSucceed()
    {
        // Arrange - create confirmed user
        const string email = "test@example.com";
        const string password = "OldPassword123!";
        await SeedUserAsync(email: email, password: password, isEmailConfirmed: true);

        var command = new ForgotPasswordCommand(Email: email);

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/forgot-password", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Note: In production, the token is sent via email.
        // The endpoint doesn't return the token for security reasons (doesn't reveal if user exists).
    }

    [Fact]
    public async Task ForgotPassword_WithNonExistentEmail_ShouldReturnSuccess()
    {
        // Arrange
        var command = new ForgotPasswordCommand(Email: "nonexistent@example.com");

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/forgot-password", command);

        // Assert
        // Should return success to avoid revealing whether user exists (security best practice)
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ForgotPassword_WithInvalidEmailFormat_ShouldReturnSuccess()
    {
        // Arrange
        var command = new ForgotPasswordCommand(Email: "invalid-email-format");

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/forgot-password", command);

        // Assert
        // Should return success to avoid revealing information (security best practice)
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ResetPassword_WithValidToken_ShouldUpdatePassword()
    {
        // Arrange - create user
        const string email = "test@example.com";
        const string oldPassword = "OldPassword123!";
        const string newPassword = "NewPassword456!";

        var user = await SeedUserAsync(email: email, password: oldPassword, isEmailConfirmed: true);

        // Generate a valid JWT reset token for this user
        var resetToken = JwtTokenService.GeneratePasswordResetToken(user.Id);

        var resetCommand = new ResetPasswordCommand(
            Token: resetToken,
            NewPassword: newPassword,
            ConfirmPassword: newPassword
        );

        // Act - reset password
        var response = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify password is updated by trying to login with new password
        var loginCommand = new LoginUserCommand(
            EmailOrUsername: email,
            Password: newPassword,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify old password no longer works
        var oldPasswordLoginCommand = new LoginUserCommand(
            EmailOrUsername: email,
            Password: oldPassword,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var oldPasswordResponse = await Client.PostAsJsonAsync("/api/auth/login", oldPasswordLoginCommand);
        oldPasswordResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ResetPassword_WithInvalidToken_ShouldReturnBadRequest()
    {
        // Arrange - create user
        const string email = "test@example.com";
        await SeedUserAsync(email: email, password: "OldPassword123!", isEmailConfirmed: true);

        var resetCommand = new ResetPasswordCommand(
            Token: "invalid-fake-token-12345",
            NewPassword: "NewPassword456!",
            ConfirmPassword: "NewPassword456!"
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ResetPassword_WithExpiredToken_ShouldReturnBadRequest()
    {
        // Arrange - create user
        const string email = "test@example.com";
        var user = await SeedUserAsync(email: email, password: "OldPassword123!", isEmailConfirmed: true);

        // Generate an expired token by creating a JWT with past expiration
        var expiredToken = CreateExpiredResetToken(user.Id);

        var resetCommand = new ResetPasswordCommand(
            Token: expiredToken,
            NewPassword: "NewPassword456!",
            ConfirmPassword: "NewPassword456!"
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ResetPassword_WithUnconfirmedEmail_ShouldReturnBadRequest()
    {
        // Arrange - create user with unconfirmed email
        const string email = "unconfirmed@example.com";
        var user = await SeedUserAsync(email: email, password: "OldPassword123!", isEmailConfirmed: false);

        // Generate valid token
        var resetToken = JwtTokenService.GeneratePasswordResetToken(user.Id);

        var resetCommand = new ResetPasswordCommand(
            Token: resetToken,
            NewPassword: "NewPassword456!",
            ConfirmPassword: "NewPassword456!"
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ResetPassword_WithInactiveUser_ShouldReturnBadRequest()
    {
        // Arrange - create inactive user
        const string email = "inactive@example.com";
        var user = await SeedUserAsync(
            email: email,
            password: "OldPassword123!",
            isEmailConfirmed: true,
            isActive: false);

        // Generate valid token
        var resetToken = JwtTokenService.GeneratePasswordResetToken(user.Id);

        var resetCommand = new ResetPasswordCommand(
            Token: resetToken,
            NewPassword: "NewPassword456!",
            ConfirmPassword: "NewPassword456!"
        );

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CompletePasswordResetFlow_ShouldWorkEndToEnd()
    {
        // Arrange - create user
        const string email = "test@example.com";
        const string oldPassword = "OldPassword123!";
        const string newPassword = "NewPassword456!";

        var user = await SeedUserAsync(email: email, password: oldPassword, isEmailConfirmed: true);

        // Act - Step 1: Request password reset (this would send email in production)
        var forgotPasswordCommand = new ForgotPasswordCommand(Email: email);
        var forgotPasswordResponse = await Client.PostAsJsonAsync("/api/auth/forgot-password", forgotPasswordCommand);

        forgotPasswordResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act - Step 2: Generate reset token (simulating extracting from email link)
        var resetToken = JwtTokenService.GeneratePasswordResetToken(user.Id);

        // Verify token structure is valid JWT
        var handler = new JwtSecurityTokenHandler();
        handler.CanReadToken(resetToken).Should().BeTrue();

        // Act - Step 3: Reset password with token
        var resetCommand = new ResetPasswordCommand(
            Token: resetToken,
            NewPassword: newPassword,
            ConfirmPassword: newPassword
        );

        var resetResponse = await Client.PostAsJsonAsync("/api/auth/reset-password", resetCommand);

        resetResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act - Step 4: Login with new password
        var loginCommand = new LoginUserCommand(
            EmailOrUsername: email,
            Password: newPassword,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var loginResponse = await Client.PostAsJsonAsync("/api/auth/login", loginCommand);

        // Assert - verify full workflow succeeded
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify old password doesn't work
        var oldPasswordLogin = new LoginUserCommand(
            EmailOrUsername: email,
            Password: oldPassword,
            TwoFactorCode: null,
            RecoveryCode: null
        );

        var oldPasswordResponse = await Client.PostAsJsonAsync("/api/auth/login", oldPasswordLogin);
        oldPasswordResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Helper method to create an expired JWT token for testing.
    /// </summary>
    private string CreateExpiredResetToken(Guid userId)
    {
        // Create a JWT token manually with past expiration
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = System.Text.Encoding.UTF8.GetBytes(
            Factory.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["JwtSettings:SecretKey"]!);

        var tokenDescriptor = new Microsoft.IdentityModel.Tokens.SecurityTokenDescriptor
        {
            Subject = new System.Security.Claims.ClaimsIdentity(new[]
            {
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, userId.ToString())
            }),
            NotBefore = DateTime.UtcNow.AddMinutes(-20), // Token was valid starting 20 minutes ago
            Expires = DateTime.UtcNow.AddMinutes(-10), // Expired 10 minutes ago
            Issuer = Factory.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["JwtSettings:Issuer"],
            Audience = Factory.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["JwtSettings:Audience"],
            SigningCredentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
                Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
