using FluentAssertions;
using Moq;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Services;

/// <summary>
/// Comprehensive unit tests for AuthenticationDomainService.
/// Tests cover two-factor authentication, recovery codes, password reset eligibility, and credentials policy.
/// </summary>
public class AuthenticationDomainServiceTests
{
    private readonly Mock<ITotpValidator> _mockTotpValidator;
    private readonly AuthenticationDomainService _sut;

    public AuthenticationDomainServiceTests()
    {
        _mockTotpValidator = new Mock<ITotpValidator>();
        _sut = new AuthenticationDomainService(_mockTotpValidator.Object);
    }

    #region ValidateTwoFactorAuthentication Tests

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenTwoFactorNotEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithoutTwoFactor();

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, "123456");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorNotEnabled");
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenSecretKeyIsNull_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactorEnabledButNoSecret();

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.NoSecretKey");
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenValidTotpProvided_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();
        var twoFactorCode = "123456";
        _mockTotpValidator
            .Setup(x => x.ValidateTotp(user.TwoFactorSecretKey, twoFactorCode))
            .Returns(true);

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, twoFactorCode);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _mockTotpValidator.Verify(x => x.ValidateTotp(user.TwoFactorSecretKey, twoFactorCode), Times.Once);
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenInvalidTotpProvided_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();
        var twoFactorCode = "999999";
        _mockTotpValidator
            .Setup(x => x.ValidateTotp(user.TwoFactorSecretKey, twoFactorCode))
            .Returns(false);

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, twoFactorCode);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.InvalidCode");
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenValidRecoveryCodeProvided_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();
        var recoveryCode = "RECOVERY1";

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, recoveryCode: recoveryCode);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenInvalidRecoveryCodeProvided_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();
        var invalidRecoveryCode = "INVALID_CODE";

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, recoveryCode: invalidRecoveryCode);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.InvalidRecoveryCode");
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenNoCodeProvided_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.InvalidCode");
    }

    [Fact]
    public void ValidateTwoFactorAuthentication_WhenEmptyCodeProvided_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();

        // Act
        var result = _sut.ValidateTwoFactorAuthentication(user, "   ", "   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.InvalidCode");
    }

    #endregion

    #region UseRecoveryCode Tests

    [Fact]
    public void UseRecoveryCode_WhenTwoFactorNotEnabled_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithoutTwoFactor();

        // Act
        var result = _sut.UseRecoveryCode(user, "RECOVERY1");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactorNotEnabled");
    }

    [Fact]
    public void UseRecoveryCode_WhenValidRecoveryCode_ShouldReturnSuccessWithUpdatedCodes()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();
        var originalCodes = user.TwoFactorRecoveryCodes;

        // Act
        var result = _sut.UseRecoveryCode(user, "RECOVERY1");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNullOrWhiteSpace();
        result.Value.Should().NotContain("RECOVERY1"); // Used code should be removed
        result.Value.Should().Contain("RECOVERY2"); // Other codes should remain
        result.Value.Should().Contain("RECOVERY3");
    }

    [Fact]
    public void UseRecoveryCode_WhenInvalidRecoveryCode_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();

        // Act
        var result = _sut.UseRecoveryCode(user, "INVALID_CODE");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.InvalidRecoveryCode");
    }

    [Fact]
    public void UseRecoveryCode_WhenNoRecoveryCodesConfigured_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithTwoFactorButNoRecoveryCodes();

        // Act
        var result = _sut.UseRecoveryCode(user, "RECOVERY1");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.TwoFactor.NoRecoveryCodes");
    }

    [Fact]
    public void UseRecoveryCode_WhenRecoveryCodeWithWhitespace_ShouldTrimAndValidate()
    {
        // Arrange
        var user = CreateUserWithTwoFactor();

        // Act
        var result = _sut.UseRecoveryCode(user, "  RECOVERY1  ");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotContain("RECOVERY1");
    }

    #endregion

    #region ValidatePasswordResetEligibility Tests

    [Fact]
    public void ValidatePasswordResetEligibility_WhenUserIsInactive_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateInactiveUser();

        // Act
        var result = _sut.ValidatePasswordResetEligibility(user);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PasswordReset.InactiveUser");
    }

    [Fact]
    public void ValidatePasswordResetEligibility_WhenEmailNotConfirmed_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithUnconfirmedEmail();

        // Act
        var result = _sut.ValidatePasswordResetEligibility(user);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PasswordReset.EmailNotConfirmed");
    }

    [Fact]
    public void ValidatePasswordResetEligibility_WhenUserIsActiveAndEmailConfirmed_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateActiveUserWithConfirmedEmail();

        // Act
        var result = _sut.ValidatePasswordResetEligibility(user);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region ValidateCredentialsPolicy Tests

    [Fact]
    public void ValidateCredentialsPolicy_WhenPasswordIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateCredentialsPolicy(null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPassword");
    }

    [Fact]
    public void ValidateCredentialsPolicy_WhenPasswordIsEmpty_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateCredentialsPolicy(string.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPassword");
    }

    [Fact]
    public void ValidateCredentialsPolicy_WhenPasswordIsWhitespace_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateCredentialsPolicy("   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.EmptyPassword");
    }

    [Fact]
    public void ValidateCredentialsPolicy_WhenPasswordIsTooShort_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateCredentialsPolicy("Short1!");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Credentials.WeakPassword");
    }

    [Theory]
    [InlineData("Password123!")]
    [InlineData("ValidPassword123")]
    [InlineData("MySecureP@ssw0rd")]
    [InlineData("12345678")] // Minimum length
    public void ValidateCredentialsPolicy_WhenPasswordMeetsRequirements_ShouldReturnSuccess(string password)
    {
        // Act
        var result = _sut.ValidateCredentialsPolicy(password);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private User CreateUserWithoutTwoFactor()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();
        return user;
    }

    private User CreateUserWithTwoFactorEnabledButNoSecret()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();

        // Use reflection to set TwoFactorEnabled without secret
        var twoFactorEnabledProp = typeof(User).GetProperty(nameof(User.TwoFactorEnabled));
        twoFactorEnabledProp?.SetValue(user, true);

        return user;
    }

    private User CreateUserWithTwoFactor()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();

        // Generate and enable 2FA
        var secretKey = "SECRET_KEY_123";
        var recoveryCodes = "[\"RECOVERY1\",\"RECOVERY2\",\"RECOVERY3\"]";
        user.GenerateTwoFactorSecret(secretKey);
        user.EnableTwoFactor(secretKey, recoveryCodes);

        return user;
    }

    private User CreateUserWithTwoFactorButNoRecoveryCodes()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();

        // Use reflection to set TwoFactorEnabled with secret but no recovery codes
        var twoFactorEnabledProp = typeof(User).GetProperty(nameof(User.TwoFactorEnabled));
        var twoFactorSecretKeyProp = typeof(User).GetProperty(nameof(User.TwoFactorSecretKey));
        twoFactorEnabledProp?.SetValue(user, true);
        twoFactorSecretKeyProp?.SetValue(user, "SECRET_KEY_123");

        return user;
    }

    private User CreateInactiveUser()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();
        user.Deactivate();
        return user;
    }

    private User CreateUserWithUnconfirmedEmail()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        // Don't confirm email
        return user;
    }

    private User CreateActiveUserWithConfirmedEmail()
    {
        var user = User.Create("Test", "User", "testuser", "test@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();
        return user;
    }

    #endregion
}
