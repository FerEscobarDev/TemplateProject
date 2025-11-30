using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using TemplateProject.Application.Abstractions.Configuration;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Login;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for LoginUserCommandHandler.
/// Tests complex login workflow including:
/// - Rate limiting and account lockout
/// - Password validation
/// - Two-factor authentication (TOTP and recovery codes)
/// - JWT token generation
/// - Refresh token creation with device tracking
/// - Session management
/// - Failed login attempt tracking
/// </summary>
public sealed class LoginUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ICryptographyService> _cryptographyServiceMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
    private readonly Mock<IRateLimitingService> _rateLimitingServiceMock;
    private readonly Mock<IAuthenticationDomainService> _authenticationDomainServiceMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IOptions<JwtOptions>> _jwtOptionsMock;
    private readonly LoginUserCommandHandler _handler;

    public LoginUserCommandHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _cryptographyServiceMock = new Mock<ICryptographyService>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
        _rateLimitingServiceMock = new Mock<IRateLimitingService>();
        _authenticationDomainServiceMock = new Mock<IAuthenticationDomainService>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _jwtOptionsMock = new Mock<IOptions<JwtOptions>>();

        _jwtOptionsMock.Setup(x => x.Value).Returns(new JwtOptions
        {
            RefreshTokenExpirationDays = 30,
            SecretKey = "test-secret-key-with-sufficient-length-for-hmac-sha256",
            Issuer = "test-issuer",
            Audience = "test-audience",
            AccessTokenExpirationMinutes = 15
        });

        _handler = new LoginUserCommandHandler(
            _userRepositoryMock.Object,
            _cryptographyServiceMock.Object,
            _jwtTokenServiceMock.Object,
            _refreshTokensRepositoryMock.Object,
            _rateLimitingServiceMock.Object,
            _authenticationDomainServiceMock.Object,
            _unitOfWorkMock.Object,
            _jwtOptionsMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidCredentials_ShouldReturnAuthenticationResponse()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();

        SetupSuccessfulLogin(user, command.Password);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.AccessToken.Should().NotBeNullOrEmpty();
        result.Value.RefreshToken.Should().NotBeNullOrEmpty();
        result.Value.ExpiresIn.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Handle_WhenAccountIsLockedOut_ShouldReturnAccountLockedError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "locked@example.com",
            "Password123!",
            null,
            null);

        var lockoutExpiration = DateTime.UtcNow.AddMinutes(15);

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _rateLimitingServiceMock
            .Setup(x => x.GetLockoutExpirationAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lockoutExpiration);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(AuthErrors.AccountLockedOut(15).Code);
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "nonexistent@example.com",
            "Password123!",
            null,
            null);

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _rateLimitingServiceMock
            .Setup(x => x.RecordFailedAttemptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidCredentials());

        _rateLimitingServiceMock.Verify(
            x => x.RecordFailedAttemptAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidPassword_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "WrongPassword!",
            null,
            null);

        var user = CreateValidUser();

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _cryptographyServiceMock
            .Setup(x => x.VerifyPassword(user, user.PasswordHash, command.Password))
            .Returns(false);

        _rateLimitingServiceMock
            .Setup(x => x.RecordFailedAttemptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidCredentials());

        _rateLimitingServiceMock.Verify(
            x => x.RecordFailedAttemptAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithInactiveUser_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "inactive@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();
        user.Deactivate();

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _rateLimitingServiceMock
            .Setup(x => x.RecordFailedAttemptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidCredentials());
    }

    [Fact]
    public async Task Handle_WithUnconfirmedEmail_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "unconfirmed@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser(confirmEmail: false);

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _rateLimitingServiceMock
            .Setup(x => x.RecordFailedAttemptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidCredentials());
    }

    [Fact]
    public async Task Handle_WithTwoFactorEnabled_WithoutCode_ShouldReturnTwoFactorRequiredError()
    {
        // Arrange
        var command = new LoginUserCommand(
            "2fa@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();
        user.EnableTwoFactor("secret", "code1,code2");

        SetupSuccessfulPasswordValidation(user, command.Password);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.TwoAuthenticationRequired());
    }

    [Fact]
    public async Task Handle_WithValidTwoFactorCode_ShouldReturnAuthenticationResponse()
    {
        // Arrange
        var command = new LoginUserCommand(
            "2fa@example.com",
            "Password123!",
            "123456",
            null);

        var user = CreateValidUser();
        user.EnableTwoFactor("secret", "code1,code2");

        SetupSuccessfulLogin(user, command.Password);

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateTwoFactorAuthentication(user, command.TwoFactorCode, command.RecoveryCode))
            .Returns(Result.Success());

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Handle_WithInvalidTwoFactorCode_ShouldReturnFailure()
    {
        // Arrange
        var command = new LoginUserCommand(
            "2fa@example.com",
            "Password123!",
            "000000",
            null);

        var user = CreateValidUser();
        user.EnableTwoFactor("secret", "code1,code2");

        SetupSuccessfulPasswordValidation(user, command.Password);

        var twoFactorError = Error.Validation("Auth.InvalidTwoFactorCode", "Invalid two-factor code");

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateTwoFactorAuthentication(user, command.TwoFactorCode, command.RecoveryCode))
            .Returns(Result.Failure(twoFactorError));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(twoFactorError);
    }

    [Fact]
    public async Task Handle_WithValidRecoveryCode_ShouldConsumeRecoveryCode()
    {
        // Arrange
        var validRecoveryCode = "recovery-code-1";
        var command = new LoginUserCommand(
            "2fa@example.com",
            "Password123!",
            null,
            validRecoveryCode);

        var user = CreateValidUser();
        user.EnableTwoFactor("secret", $"{validRecoveryCode},code2");

        SetupSuccessfulLogin(user, command.Password);

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateTwoFactorAuthentication(user, command.TwoFactorCode, command.RecoveryCode))
            .Returns(Result.Success());

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.UpdateAsync(user, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldGenerateAccessToken()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();
        var expectedAccessToken = "jwt-access-token";

        SetupSuccessfulLogin(user, command.Password);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateAccessToken(user))
            .Returns(expectedAccessToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be(expectedAccessToken);

        _jwtTokenServiceMock.Verify(
            x => x.GenerateAccessToken(user),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldGenerateRefreshToken()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();
        var expectedRefreshTokenValue = "refresh-token-value";
        var expectedRefreshTokenHash = "refresh-token-hash";

        SetupSuccessfulLogin(user, command.Password);

        _cryptographyServiceMock
            .Setup(x => x.GenerateSecureToken())
            .Returns(expectedRefreshTokenValue);

        _cryptographyServiceMock
            .Setup(x => x.Hash(expectedRefreshTokenValue))
            .Returns(expectedRefreshTokenHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.RefreshToken.Should().Be(expectedRefreshTokenValue);

        _cryptographyServiceMock.Verify(
            x => x.GenerateSecureToken(),
            Times.Once);

        _cryptographyServiceMock.Verify(
            x => x.Hash(expectedRefreshTokenValue),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldStoreRefreshTokenInRepository()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();

        SetupSuccessfulLogin(user, command.Password);

        RefreshToken? capturedRefreshToken = null;
        _refreshTokensRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => capturedRefreshToken = token)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _refreshTokensRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()),
            Times.Once);

        capturedRefreshToken.Should().NotBeNull();
        capturedRefreshToken!.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldResetFailedAttempts()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();

        SetupSuccessfulLogin(user, command.Password);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _rateLimitingServiceMock.Verify(
            x => x.ResetFailedAttemptsAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();

        SetupSuccessfulLogin(user, command.Password);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithFailedLogin_ShouldRecordFailedAttempt()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "WrongPassword!",
            null,
            null);

        var user = CreateValidUser();

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _cryptographyServiceMock
            .Setup(x => x.VerifyPassword(user, user.PasswordHash, command.Password))
            .Returns(false);

        _rateLimitingServiceMock
            .Setup(x => x.RecordFailedAttemptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        _rateLimitingServiceMock.Verify(
            x => x.RecordFailedAttemptAsync(command.EmailOrUsername, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithSuccessfulLogin_ShouldReturnExpiresIn()
    {
        // Arrange
        var command = new LoginUserCommand(
            "testuser@example.com",
            "Password123!",
            null,
            null);

        var user = CreateValidUser();
        var expectedExpiresIn = 900; // 15 minutes

        SetupSuccessfulLogin(user, command.Password);

        _jwtTokenServiceMock
            .Setup(x => x.GetExpirationSeconds())
            .Returns(expectedExpiresIn);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ExpiresIn.Should().Be(expectedExpiresIn);
    }

    // Helper methods

    private static User CreateValidUser(bool confirmEmail = true)
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            "testuser@example.com",
            "hashedPassword123");

        var user = userResult.Value;

        if (confirmEmail)
        {
            user.ConfirmEmail();
        }

        return user;
    }

    private void SetupSuccessfulPasswordValidation(User user, string password)
    {
        _rateLimitingServiceMock
            .Setup(x => x.IsLockedOutAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _cryptographyServiceMock
            .Setup(x => x.VerifyPassword(user, user.PasswordHash, password))
            .Returns(true);
    }

    private void SetupSuccessfulLogin(User user, string password)
    {
        SetupSuccessfulPasswordValidation(user, password);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateAccessToken(user))
            .Returns("jwt-access-token");

        _jwtTokenServiceMock
            .Setup(x => x.GetExpirationSeconds())
            .Returns(900);

        _cryptographyServiceMock
            .Setup(x => x.GenerateSecureToken())
            .Returns("refresh-token-value");

        _cryptographyServiceMock
            .Setup(x => x.Hash(It.IsAny<string>()))
            .Returns("refresh-token-hash");

        _rateLimitingServiceMock
            .Setup(x => x.ResetFailedAttemptsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }
}
