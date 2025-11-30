using FluentAssertions;
using TemplateProject.Domain.Users;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity state management (activate, deactivate).
/// </summary>
public class UserStateManagementTests
{
    private User CreateValidUser()
    {
        return User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
    }

    #region Deactivate Tests

    [Fact]
    public void Deactivate_ActiveUser_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        user.IsActive.Should().BeTrue();

        // Act
        var result = user.Deactivate();

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Deactivate_AlreadyInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();

        // Act
        var result = user.Deactivate();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.AlreadyDeactivated");
    }

    [Fact]
    public void Deactivate_ShouldNotAffectOtherProperties()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        var email = user.Email.Value;
        var userName = user.UserName.Value;
        var passwordHash = user.PasswordHash;
        var emailConfirmed = user.EmailConfirmed;

        // Act
        user.Deactivate();

        // Assert
        user.Email.Value.Should().Be(email);
        user.UserName.Value.Should().Be(userName);
        user.PasswordHash.Should().Be(passwordHash);
        user.EmailConfirmed.Should().Be(emailConfirmed);
    }

    #endregion

    #region Activate Tests

    [Fact]
    public void Activate_InactiveUser_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        user.IsActive.Should().BeFalse();

        // Act
        var result = user.Activate();

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Activate_AlreadyActiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.IsActive.Should().BeTrue();

        // Act
        var result = user.Activate();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.AlreadyActive");
    }

    [Fact]
    public void Activate_ShouldNotAffectOtherProperties()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        var email = user.Email.Value;
        var userName = user.UserName.Value;
        var passwordHash = user.PasswordHash;
        var emailConfirmed = user.EmailConfirmed;

        // Act
        user.Activate();

        // Assert
        user.Email.Value.Should().Be(email);
        user.UserName.Value.Should().Be(userName);
        user.PasswordHash.Should().Be(passwordHash);
        user.EmailConfirmed.Should().Be(emailConfirmed);
    }

    #endregion

    #region State Transition Tests

    [Fact]
    public void StateTransition_DeactivateAndReactivate_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert - Initially active
        user.IsActive.Should().BeTrue();

        // Act & Assert - Deactivate
        var deactivateResult = user.Deactivate();
        deactivateResult.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();

        // Act & Assert - Reactivate
        var activateResult = user.Activate();
        activateResult.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void StateTransition_MultipleDeactivateReactivateCycles_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert - Cycle 1
        user.Deactivate().IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
        user.Activate().IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeTrue();

        // Act & Assert - Cycle 2
        user.Deactivate().IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
        user.Activate().IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeTrue();
    }

    #endregion

    #region CanLogin Tests

    [Fact]
    public void CanLogin_ActiveAndConfirmedUser_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();

        // Act & Assert
        user.CanLogin().Should().BeTrue();
    }

    [Fact]
    public void CanLogin_InactiveUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        // Act & Assert
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void CanLogin_ActiveButUnconfirmedUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void CanLogin_InactiveAndUnconfirmedUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();

        // Act & Assert
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void CanLogin_AfterReactivation_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();
        user.CanLogin().Should().BeFalse();

        // Act
        user.Activate();

        // Assert
        user.CanLogin().Should().BeTrue();
    }

    #endregion

    #region Business Rules Impact Tests

    [Fact]
    public void Deactivate_ShouldPreventLogin()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.CanLogin().Should().BeTrue();

        // Act
        user.Deactivate();

        // Assert
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void Deactivate_ShouldPreventPasswordValidation()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        // Act
        var result = user.ValidateCredentials("password", "$2a$11$hash");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.InactiveUser");
    }

    [Fact]
    public void Deactivate_ShouldPreventPasswordReset()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        // Act
        var result = user.CanResetPassword();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PasswordReset.InactiveUser");
    }

    [Fact]
    public void Deactivate_ShouldPreventRoleAssignment()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();
        var role = Domain.Users.ValueObjects.Role.Create("Admin", "Administrator role", false).Value;

        // Act
        var result = user.AssignRole(role, Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Role.InactiveUser");
    }

    [Fact]
    public void Deactivate_ShouldPreventPermissionGrant()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();
        var permission = Domain.Users.ValueObjects.Permission.Create("users.read", "Users", "Read users").Value;

        // Act
        var result = user.GrantPermission(permission, Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.InactiveUser");
    }

    [Fact]
    public void Deactivate_ShouldPreventSessionRevocation()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        // Act
        var result = user.RevokeAllSessions();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Session.InactiveUser");
    }

    [Fact]
    public void Deactivate_ShouldPreventExternalProviderLinking()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        var provider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "123456", "Google").Value;
        var externalIdentity = Domain.Users.Entities.ExternalIdentity.Link(
            user.Id,
            provider,
            "external@example.com").Value;

        // Act
        var result = user.LinkExternalProvider(externalIdentity);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.ExternalProvider.InactiveUser");
    }

    #endregion

    #region Initial State Tests

    [Fact]
    public void Create_ShouldSetUserAsActive()
    {
        // Arrange & Act
        var user = CreateValidUser();

        // Assert
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldSetEmailAsUnconfirmed()
    {
        // Arrange & Act
        var user = CreateValidUser();

        // Assert
        user.EmailConfirmed.Should().BeFalse();
    }

    #endregion
}
