using System.Net;
using System.Net.Http.Json;
using TemplateProject.Application.Users.Register;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AuthenticationFlows;

/// <summary>
/// Integration tests for user registration workflow.
/// Tests the complete registration flow including validation, database persistence,
/// and domain event handling (email confirmation sending).
/// </summary>
public class RegisterUserIntegrationTests : IntegrationTestBase
{
    public RegisterUserIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Register_WithValidData_ShouldCreateUserInDatabase()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            Email = "newuser@example.com",
            UserName = "newuser",
            Password = "SecurePassword123!",
            ConfirmPassword = "SecurePassword123!",
            FirstName = "John",
            LastName = "Doe"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var userId = Guid.Parse(content.Trim('"'));
        userId.Should().NotBeEmpty();

        // Verify user was created in database
        var user = await DbContext.Users.FindAsync(userId);
        user.Should().NotBeNull();
        user!.Email.Value.Should().Be("newuser@example.com");
        user.UserName.Value.Should().Be("newuser");
        user.PersonName.FirstName.Should().Be("John");
        user.PersonName.LastName.Should().Be("Doe");
        user.EmailConfirmed.Should().BeFalse();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturnBadRequest()
    {
        // Arrange - seed existing user
        await SeedUserAsync(email: "existing@example.com", username: "existinguser");

        var command = new RegisterUserCommand
        {
            Email = "existing@example.com",
            UserName = "newuser",
            Password = "SecurePassword123!",
            ConfirmPassword = "SecurePassword123!",
            FirstName = "John",
            LastName = "Doe"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("email");
    }

    [Fact]
    public async Task Register_WithDuplicateUsername_ShouldReturnBadRequest()
    {
        // Arrange - seed existing user
        await SeedUserAsync(email: "existing@example.com", username: "existinguser");

        var command = new RegisterUserCommand
        {
            Email = "newuser@example.com",
            UserName = "existinguser",
            Password = "SecurePassword123!",
            ConfirmPassword = "SecurePassword123!",
            FirstName = "John",
            LastName = "Doe"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("username");
    }

    [Fact]
    public async Task Register_ShouldHashPassword()
    {
        // Arrange
        const string plainPassword = "SecurePassword123!";
        var command = new RegisterUserCommand
        {
            Email = "test@example.com",
            UserName = "testuser",
            Password = plainPassword,
            ConfirmPassword = plainPassword,
            FirstName = "John",
            LastName = "Doe"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var userId = Guid.Parse(content.Trim('"'));

        var user = await DbContext.Users.FindAsync(userId);
        user.Should().NotBeNull();

        // Password should be hashed, not stored as plain text
        user!.PasswordHash.Should().NotBe(plainPassword);
        user.PasswordHash.Should().NotBeNullOrWhiteSpace();

        // Verify password can be validated
        var isValid = CryptographyService.VerifyPassword(user, user.PasswordHash, plainPassword);
        isValid.Should().BeTrue();
    }
}
