using FluentAssertions;
using TemplateProject.Domain.Users;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity password management functionality.
/// </summary>
public class UserPasswordManagementTests
{
    private const string ValidPasswordHash = "$2a$11$hashedpassword";
    private const string NewPasswordHash = "$2a$11$newhashedpassword";

    private User CreateValidUser()
    {
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            ValidPasswordHash).Value;
        user.ConfirmEmail();
        user.ClearDomainEvents();
        return user;
    }

    #region ValidateCredentials Tests

    [Fact]
    public void ValidateCredentials_WithActiveAndConfirmedUser_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.ValidateCredentials("password123", ValidPasswordHash);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
    }

    [Fact]
    public void ValidateCredentials_WithEmptyPassword_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.ValidateCredentials("", ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPassword");
    }

    [Fact]
    public void ValidateCredentials_WithWhitespacePassword_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.ValidateCredentials("   ", ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPassword");
    }

    [Fact]
    public void ValidateCredentials_WithEmptyPasswordHash_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.ValidateCredentials("password123", "");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPasswordHash");
    }

    [Fact]
    public void ValidateCredentials_WithInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();

        // Act
        var result = user.ValidateCredentials("password123", ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.InactiveUser");
    }

    [Fact]
    public void ValidateCredentials_WithUnconfirmedEmail_ShouldReturnFailure()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            ValidPasswordHash).Value;

        // Act
        var result = user.ValidateCredentials("password123", ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmailNotConfirmed");
    }

    #endregion

    #region CanResetPassword Tests

    [Fact]
    public void CanResetPassword_WithActiveAndConfirmedUser_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.CanResetPassword();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
    }

    [Fact]
    public void CanResetPassword_WithInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();

        // Act
        var result = user.CanResetPassword();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PasswordReset.InactiveUser");
    }

    [Fact]
    public void CanResetPassword_WithUnconfirmedEmail_ShouldReturnFailure()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            ValidPasswordHash).Value;

        // Act
        var result = user.CanResetPassword();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PasswordReset.EmailNotConfirmed");
    }

    #endregion

    #region UpdatePassword Tests

    [Fact]
    public void UpdatePassword_WithValidHash_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.UpdatePassword(NewPasswordHash);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.PasswordHash.Should().Be(NewPasswordHash);
    }

    [Fact]
    public void UpdatePassword_WithEmptyHash_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var originalHash = user.PasswordHash;

        // Act
        var result = user.UpdatePassword("");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Password.Empty");
        user.PasswordHash.Should().Be(originalHash);
    }

    [Fact]
    public void UpdatePassword_WithWhitespaceHash_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var originalHash = user.PasswordHash;

        // Act
        var result = user.UpdatePassword("   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Password.Empty");
        user.PasswordHash.Should().Be(originalHash);
    }

    [Fact]
    public void UpdatePassword_WithNullHash_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var originalHash = user.PasswordHash;

        // Act
        var result = user.UpdatePassword(null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        user.PasswordHash.Should().Be(originalHash);
    }

    [Fact]
    public void UpdatePassword_ShouldReplaceOldPassword()
    {
        // Arrange
        var user = CreateValidUser();
        var originalHash = user.PasswordHash;

        // Act
        user.UpdatePassword(NewPasswordHash);

        // Assert
        user.PasswordHash.Should().NotBe(originalHash);
        user.PasswordHash.Should().Be(NewPasswordHash);
    }

    [Fact]
    public void UpdatePassword_MultipleTimes_ShouldUpdateEachTime()
    {
        // Arrange
        var user = CreateValidUser();
        var hash1 = "$2a$11$hash1";
        var hash2 = "$2a$11$hash2";
        var hash3 = "$2a$11$hash3";

        // Act & Assert
        user.UpdatePassword(hash1);
        user.PasswordHash.Should().Be(hash1);

        user.UpdatePassword(hash2);
        user.PasswordHash.Should().Be(hash2);

        user.UpdatePassword(hash3);
        user.PasswordHash.Should().Be(hash3);
    }

    #endregion

    #region HasPassword Tests

    [Fact]
    public void HasPassword_WithPasswordSet_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasPassword().Should().BeTrue();
    }

    [Fact]
    public void HasPassword_AfterPasswordUpdate_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        user.UpdatePassword(NewPasswordHash);

        // Act & Assert
        user.HasPassword().Should().BeTrue();
    }

    #endregion

    #region Password Management Workflow Tests

    [Fact]
    public void PasswordManagementWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var originalHash = user.PasswordHash;

        // Act & Assert - Check can reset password
        var canResetResult = user.CanResetPassword();
        canResetResult.IsSuccess.Should().BeTrue();

        // Act & Assert - Validate credentials
        var validateResult = user.ValidateCredentials("password123", originalHash);
        validateResult.IsSuccess.Should().BeTrue();

        // Act & Assert - Update password
        var updateResult = user.UpdatePassword(NewPasswordHash);
        updateResult.IsSuccess.Should().BeTrue();
        user.PasswordHash.Should().Be(NewPasswordHash);
        user.PasswordHash.Should().NotBe(originalHash);

        // Act & Assert - Verify has password
        user.HasPassword().Should().BeTrue();
    }

    [Fact]
    public void PasswordManagement_InactiveUser_ShouldBlockAllOperations()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();

        // Act & Assert
        user.CanResetPassword().IsFailure.Should().BeTrue();
        user.ValidateCredentials("password", ValidPasswordHash).IsFailure.Should().BeTrue();

        // Update password should still work (it's a technical operation)
        user.UpdatePassword(NewPasswordHash).IsSuccess.Should().BeTrue();
    }

    #endregion
}
