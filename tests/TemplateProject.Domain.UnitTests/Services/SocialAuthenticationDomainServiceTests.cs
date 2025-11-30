using FluentAssertions;
using Moq;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Services;

/// <summary>
/// Comprehensive unit tests for SocialAuthenticationDomainService.
/// Tests cover OAuth claim validation, user creation from OAuth, provider linking/unlinking, and social login validation.
/// </summary>
public class SocialAuthenticationDomainServiceTests
{
    private readonly Mock<IUserUniquenessChecker> _mockUniquenessChecker;
    private readonly SocialAuthenticationDomainService _sut;

    public SocialAuthenticationDomainServiceTests()
    {
        _mockUniquenessChecker = new Mock<IUserUniquenessChecker>();
        _sut = new SocialAuthenticationDomainService(_mockUniquenessChecker.Object);
    }

    #region ValidateOAuthClaims Tests

    [Fact]
    public void ValidateOAuthClaims_WhenProviderNameIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims(null, "provider123", "test@example.com");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProvider");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenProviderNameIsEmpty_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims(string.Empty, "provider123", "test@example.com");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProvider");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenProviderIdIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", null, "test@example.com");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProviderId");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenProviderIdIsEmpty_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", string.Empty, "test@example.com");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProviderId");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenEmailIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", "provider123", null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.EmailRequired");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenEmailIsEmpty_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", "provider123", string.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.EmailRequired");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenValidClaims_ShouldReturnSuccess()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", "123456789", "test@example.com", "John Doe");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.ProviderName.Should().Be("google");
        result.Value.ProviderId.Should().Be("123456789");
    }

    [Fact]
    public void ValidateOAuthClaims_WhenValidClaimsWithoutName_ShouldReturnSuccess()
    {
        // Act
        var result = _sut.ValidateOAuthClaims("google", "123456789", "test@example.com");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Theory]
    [InlineData("   google   ", "   123456   ", "   test@example.com   ")] // With whitespace
    [InlineData("Google", "123", "Test@Example.com")] // Mixed case
    public void ValidateOAuthClaims_WhenValidClaimsWithWhitespace_ShouldTrimAndReturnSuccess(
        string providerName, string providerId, string email)
    {
        // Act
        var result = _sut.ValidateOAuthClaims(providerName, providerId, email);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ProviderName.Should().Be(providerName.Trim().ToLowerInvariant());
    }

    #endregion

    #region PrepareUserCreationFromOAuth Tests

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenEmailIsInvalid_ShouldReturnFailure()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("invalid-email", "John", "Doe", provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Email.Invalid");
    }

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenEmailAlreadyExists_ShouldReturnFailure()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;
        _mockUniquenessChecker
            .Setup(x => x.IsEmailUniqueAsync("test@example.com", default))
            .ReturnsAsync(false); // Email is not unique

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("test@example.com", "John", "Doe", provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.EmailAlreadyExists");
    }

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenValidData_ShouldReturnSuccessWithGeneratedUsername()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;
        _mockUniquenessChecker
            .Setup(x => x.IsEmailUniqueAsync("john.doe@example.com", default))
            .ReturnsAsync(true);
        _mockUniquenessChecker
            .Setup(x => x.IsUserNameUniqueAsync("john.doe", default))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("john.doe@example.com", "John", "Doe", provider);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Value.Should().Be("john.doe@example.com");
        result.Value.PersonName.FirstName.Should().Be("John");
        result.Value.PersonName.LastName.Should().Be("Doe");
        result.Value.UserName.Value.Should().Be("john.doe");
    }

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenUsernameExists_ShouldAppendNumber()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;
        _mockUniquenessChecker
            .Setup(x => x.IsEmailUniqueAsync("john.doe@example.com", default))
            .ReturnsAsync(true);

        // First username is taken
        _mockUniquenessChecker
            .Setup(x => x.IsUserNameUniqueAsync("john.doe", default))
            .ReturnsAsync(false);

        // Second username is available
        _mockUniquenessChecker
            .Setup(x => x.IsUserNameUniqueAsync("john.doe1", default))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("john.doe@example.com", "John", "Doe", provider);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.UserName.Value.Should().Be("john.doe1");
    }

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenFirstNameHasSpecialCharacters_ShouldCleanUsername()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;
        _mockUniquenessChecker
            .Setup(x => x.IsEmailUniqueAsync("test@example.com", default))
            .ReturnsAsync(true);
        _mockUniquenessChecker
            .Setup(x => x.IsUserNameUniqueAsync("test", default))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("test@example.com", "John@#$", "Doe", provider);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.UserName.Value.Should().NotContain("@");
        result.Value.UserName.Value.Should().NotContain("#");
        result.Value.UserName.Value.Should().NotContain("$");
    }

    [Fact]
    public async Task PrepareUserCreationFromOAuth_WhenLastNameIsNull_ShouldReturnFailure()
    {
        // Arrange - PersonName requires both first and last name, so this should fail
        var provider = ExternalProvider.Create("google", "123456", "Google User").Value;
        _mockUniquenessChecker
            .Setup(x => x.IsEmailUniqueAsync("test@example.com", default))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.PrepareUserCreationFromOAuth("test@example.com", "John", null, provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.PersonName.LastNameEmpty");
    }

    #endregion

    #region ValidateProviderLinking Tests

    [Fact]
    public void ValidateProviderLinking_WhenUserIsNull_ShouldReturnFailure()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456").Value;

        // Act
        var result = _sut.ValidateProviderLinking(null!, provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidUser");
    }

    [Fact]
    public void ValidateProviderLinking_WhenProviderIsNull_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateActiveUser();

        // Act
        var result = _sut.ValidateProviderLinking(user, null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProvider");
    }

    [Fact]
    public void ValidateProviderLinking_WhenUserIsInactive_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateInactiveUser();
        var provider = ExternalProvider.Create("google", "123456").Value;

        // Act
        var result = _sut.ValidateProviderLinking(user, provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InactiveUser");
    }

    [Fact]
    public void ValidateProviderLinking_WhenEmailNotConfirmed_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateUserWithUnconfirmedEmail();
        var provider = ExternalProvider.Create("google", "123456").Value;

        // Act
        var result = _sut.ValidateProviderLinking(user, provider);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.EmailNotConfirmed");
    }

    [Fact]
    public void ValidateProviderLinking_WhenValidUser_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateActiveUser();
        var provider = ExternalProvider.Create("google", "123456").Value;

        // Act
        var result = _sut.ValidateProviderLinking(user, provider);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region ValidateSocialLoginAttempt Tests

    [Fact]
    public void ValidateSocialLoginAttempt_WhenProviderIsNull_ShouldReturnFailure()
    {
        // Arrange
        var internalEmail = Email.Create("test@example.com").Value;

        // Act
        var result = _sut.ValidateSocialLoginAttempt(null!, "test@example.com", internalEmail);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidProvider");
    }

    [Fact]
    public void ValidateSocialLoginAttempt_WhenExternalEmailIsNull_ShouldReturnFailure()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456").Value;
        var internalEmail = Email.Create("test@example.com").Value;

        // Act
        var result = _sut.ValidateSocialLoginAttempt(provider, null!, internalEmail);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidExternalEmail");
    }

    [Fact]
    public void ValidateSocialLoginAttempt_WhenExternalEmailIsEmpty_ShouldReturnFailure()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456").Value;
        var internalEmail = Email.Create("test@example.com").Value;

        // Act
        var result = _sut.ValidateSocialLoginAttempt(provider, string.Empty, internalEmail);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidExternalEmail");
    }

    [Fact]
    public void ValidateSocialLoginAttempt_WhenEmailsMatch_ShouldReturnSuccess()
    {
        // Arrange
        var provider = ExternalProvider.Create("google", "123456").Value;
        var internalEmail = Email.Create("test@example.com").Value;

        // Act
        var result = _sut.ValidateSocialLoginAttempt(provider, "test@example.com", internalEmail);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateSocialLoginAttempt_WhenEmailsDontMatch_ShouldStillReturnSuccess()
    {
        // Arrange - Email mismatch is a warning, not a blocking error
        var provider = ExternalProvider.Create("google", "123456").Value;
        var internalEmail = Email.Create("internal@example.com").Value;

        // Act
        var result = _sut.ValidateSocialLoginAttempt(provider, "external@example.com", internalEmail);

        // Assert
        result.IsSuccess.Should().BeTrue(); // This is intentional per the implementation
    }

    #endregion

    #region ValidateProviderUnlinking Tests

    [Fact]
    public void ValidateProviderUnlinking_WhenUserIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateProviderUnlinking(null!, hasPassword: true, otherExternalProvidersCount: 0);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InvalidUser");
    }

    [Fact]
    public void ValidateProviderUnlinking_WhenUserIsInactive_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateInactiveUser();

        // Act
        var result = _sut.ValidateProviderUnlinking(user, hasPassword: true, otherExternalProvidersCount: 0);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.InactiveUser");
    }

    [Fact]
    public void ValidateProviderUnlinking_WhenLastProviderWithoutPassword_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateActiveUser();

        // Act - Trying to unlink the last provider without a password
        var result = _sut.ValidateProviderUnlinking(user, hasPassword: false, otherExternalProvidersCount: 0);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("SocialAuth.CannotUnlinkLastProvider");
        result.Error.Description.Should().Contain("password");
    }

    [Fact]
    public void ValidateProviderUnlinking_WhenLastProviderWithPassword_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateActiveUser();

        // Act - User has password, can unlink last provider
        var result = _sut.ValidateProviderUnlinking(user, hasPassword: true, otherExternalProvidersCount: 0);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateProviderUnlinking_WhenMultipleProvidersWithoutPassword_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateActiveUser();

        // Act - Has other providers, can unlink even without password
        var result = _sut.ValidateProviderUnlinking(user, hasPassword: false, otherExternalProvidersCount: 1);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateProviderUnlinking_WhenMultipleProvidersWithPassword_ShouldReturnSuccess()
    {
        // Arrange
        var user = CreateActiveUser();

        // Act - Has both password and other providers
        var result = _sut.ValidateProviderUnlinking(user, hasPassword: true, otherExternalProvidersCount: 2);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private User CreateActiveUser()
    {
        var user = User.Create("Test", "User", "testuser", "user@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();
        return user;
    }

    private User CreateInactiveUser()
    {
        var user = CreateActiveUser();
        user.Deactivate();
        return user;
    }

    private User CreateUserWithUnconfirmedEmail()
    {
        var user = User.Create("Test", "User", "testuser", "user@example.com", "HashedPassword123").Value;
        // Don't confirm email
        return user;
    }

    #endregion
}
