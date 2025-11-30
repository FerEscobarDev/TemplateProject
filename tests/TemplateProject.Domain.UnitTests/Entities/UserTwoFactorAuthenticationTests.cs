using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity two-factor authentication functionality.
/// </summary>
public class UserTwoFactorAuthenticationTests
{
    private const string ValidSecretKey = "JBSWY3DPEHPK3PXP";
    private const string ValidRecoveryCodes = "CODE1,CODE2,CODE3,CODE4,CODE5";

    private User CreateValidUser()
    {
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
        user.ConfirmEmail();
        user.ClearDomainEvents();
        return user;
    }

    #region GenerateTwoFactorSecret Tests

    [Fact]
    public void GenerateTwoFactorSecret_WithConfirmedEmail_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.GenerateTwoFactorSecret(ValidSecretKey);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.TwoFactorSecretKey.Should().Be(ValidSecretKey);
        user.TwoFactorEnabled.Should().BeFalse(); // Not enabled yet, just generated
    }

    [Fact]
    public void GenerateTwoFactorSecret_WithUnconfirmedEmail_ShouldReturnFailure()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;

        // Act
        var result = user.GenerateTwoFactorSecret(ValidSecretKey);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.EmailNotConfirmed");
    }

    [Fact]
    public void GenerateTwoFactorSecret_WhenTwoFactorAlreadyEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Act
        var result = user.GenerateTwoFactorSecret("NEWSECRETKEY");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorAlreadyEnabled");
    }

    #endregion

    #region EnableTwoFactor Tests

    [Fact]
    public void EnableTwoFactor_WithConfirmedEmail_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeTrue();
        user.TwoFactorSecretKey.Should().Be(ValidSecretKey);
        user.TwoFactorRecoveryCodes.Should().Be(ValidRecoveryCodes);
    }

    [Fact]
    public void EnableTwoFactor_WithConfirmedEmail_ShouldRaiseDomainEvent()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Assert
        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().HaveCount(1);

        var twoFactorEvent = domainEvents.First() as UserTwoFactorEnabledDomainEvent;
        twoFactorEvent.Should().NotBeNull();
        twoFactorEvent!.UserId.Should().Be(user.Id);
        twoFactorEvent.Email.Should().Be(user.Email.Value);
    }

    [Fact]
    public void EnableTwoFactor_WithUnconfirmedEmail_ShouldReturnFailure()
    {
        // Arrange
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;

        // Act
        var result = user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.EmailNotConfirmed");
        user.TwoFactorEnabled.Should().BeFalse();
    }

    [Fact]
    public void EnableTwoFactor_WhenAlreadyEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);
        user.ClearDomainEvents();

        // Act
        var result = user.EnableTwoFactor("NEWSECRET", "NEWCODES");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorAlreadyEnabled");
        user.GetDomainEvents().Should().BeEmpty();
    }

    #endregion

    #region DisableTwoFactor Tests

    [Fact]
    public void DisableTwoFactor_WhenEnabled_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Act
        var result = user.DisableTwoFactor();

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeFalse();
        user.TwoFactorSecretKey.Should().BeNull();
        user.TwoFactorRecoveryCodes.Should().BeNull();
    }

    [Fact]
    public void DisableTwoFactor_WhenNotEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.DisableTwoFactor();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorNotEnabled");
    }

    [Fact]
    public void DisableTwoFactor_ShouldClearAllTwoFactorData()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);

        // Act
        user.DisableTwoFactor();

        // Assert
        user.TwoFactorEnabled.Should().BeFalse();
        user.TwoFactorSecretKey.Should().BeNull();
        user.TwoFactorRecoveryCodes.Should().BeNull();
    }

    #endregion

    #region UseRecoveryCode Tests

    [Fact]
    public void UseRecoveryCode_WhenTwoFactorEnabled_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);
        var newRecoveryCodes = "NEWCODE1,NEWCODE2,NEWCODE3";

        // Act
        var result = user.UseRecoveryCode(newRecoveryCodes);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.TwoFactorRecoveryCodes.Should().Be(newRecoveryCodes);
    }

    [Fact]
    public void UseRecoveryCode_WhenTwoFactorNotEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.UseRecoveryCode("NEWCODES");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorNotEnabled");
    }

    [Fact]
    public void UseRecoveryCode_ShouldUpdateRecoveryCodes()
    {
        // Arrange
        var user = CreateValidUser();
        user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);
        var originalCodes = user.TwoFactorRecoveryCodes;
        var newCodes = "UPDATED1,UPDATED2,UPDATED3";

        // Act
        user.UseRecoveryCode(newCodes);

        // Assert
        user.TwoFactorRecoveryCodes.Should().NotBe(originalCodes);
        user.TwoFactorRecoveryCodes.Should().Be(newCodes);
    }

    #endregion

    #region UseRecoveryCodeSafely Tests (with AuthenticationDomainService)

    // Note: Testing UseRecoveryCodeSafely with actual AuthenticationDomainService
    // requires integration testing with a real ITotpValidator implementation.
    // This method is primarily tested through integration tests as it involves
    // coordination between User entity and AuthenticationDomainService.
    // Unit testing focus is on the simpler UseRecoveryCode method above.

    #endregion

    #region Integration Tests

    [Fact]
    public void TwoFactorWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert - Generate secret
        var generateResult = user.GenerateTwoFactorSecret(ValidSecretKey);
        generateResult.IsSuccess.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeFalse();

        // Act & Assert - Enable two-factor
        var enableResult = user.EnableTwoFactor(ValidSecretKey, ValidRecoveryCodes);
        enableResult.IsSuccess.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeTrue();

        // Act & Assert - Use recovery code
        var useCodeResult = user.UseRecoveryCode("NEWCODES");
        useCodeResult.IsSuccess.Should().BeTrue();

        // Act & Assert - Disable two-factor
        var disableResult = user.DisableTwoFactor();
        disableResult.IsSuccess.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeFalse();
        user.TwoFactorSecretKey.Should().BeNull();
        user.TwoFactorRecoveryCodes.Should().BeNull();
    }

    #endregion
}
