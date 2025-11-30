using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.ForgotPassword;
using TemplateProject.Application.Users.ResetPassword;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for ForgotPasswordCommandHandler and ResetPasswordCommandHandler.
/// Tests password reset workflow including:
/// - Forgot password token generation and email sending
/// - Security consideration (no user enumeration)
/// - Token validation for reset
/// - Password policy validation
/// - Password reset eligibility checks
/// - Password hashing and update
/// </summary>
public sealed class ForgotPasswordCommandHandlerTests
{
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IAuthEmailSender> _authEmailSenderMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly ForgotPasswordCommandHandler _handler;

    public ForgotPasswordCommandHandlerTests()
    {
        _configurationMock = new Mock<IConfiguration>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _authEmailSenderMock = new Mock<IAuthEmailSender>();
        _userRepositoryMock = new Mock<IUserRepository>();

        _handler = new ForgotPasswordCommandHandler(
            _configurationMock.Object,
            _jwtTokenServiceMock.Object,
            _authEmailSenderMock.Object,
            _userRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldSendPasswordResetEmail()
    {
        // Arrange
        var command = new ForgotPasswordCommand("test@example.com");
        var user = CreateUser();
        var expectedToken = "reset-token";
        var frontendBaseUrl = "http://localhost:3000";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GeneratePasswordResetToken(user.Id))
            .Returns(expectedToken);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _jwtTokenServiceMock.Verify(
            x => x.GeneratePasswordResetToken(user.Id),
            Times.Once);

        _authEmailSenderMock.Verify(
            x => x.SendPasswordResetLinkAsync(
                user,
                user.Email.Value,
                $"{frontendBaseUrl}/reset-password?token={expectedToken}"),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnSuccessWithoutSendingEmail()
    {
        // Arrange
        var command = new ForgotPasswordCommand("nonexistent@example.com");

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _jwtTokenServiceMock.Verify(
            x => x.GeneratePasswordResetToken(It.IsAny<Guid>()),
            Times.Never);

        _authEmailSenderMock.Verify(
            x => x.SendPasswordResetLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithInvalidEmailFormat_ShouldReturnSuccessWithoutChecking()
    {
        // Arrange
        var command = new ForgotPasswordCommand("not-an-email");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.GetByEmailOrUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _authEmailSenderMock.Verify(
            x => x.SendPasswordResetLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithValidEmail_ShouldGeneratePasswordResetToken()
    {
        // Arrange
        var command = new ForgotPasswordCommand("test@example.com");
        var user = CreateUser();
        var expectedToken = "unique-reset-token";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GeneratePasswordResetToken(user.Id))
            .Returns(expectedToken);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _jwtTokenServiceMock.Verify(
            x => x.GeneratePasswordResetToken(user.Id),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEmail_ShouldIncludeTokenInResetLink()
    {
        // Arrange
        var command = new ForgotPasswordCommand("test@example.com");
        var user = CreateUser();
        var token = "reset-token-123";
        var frontendBaseUrl = "http://localhost:3000";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GeneratePasswordResetToken(user.Id))
            .Returns(token);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _authEmailSenderMock.Verify(
            x => x.SendPasswordResetLinkAsync(
                user,
                user.Email.Value,
                It.Is<string>(link => link.Contains(token))),
            Times.Once);
    }

    private static User CreateUser()
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "hashedPassword123");

        var user = userResult.Value;
        user.ConfirmEmail();

        return user;
    }
}

public sealed class ResetPasswordCommandHandlerTests
{
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<ICryptographyService> _cryptographyServiceMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IAuthenticationDomainService> _authenticationDomainServiceMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ResetPasswordCommandHandler _handler;

    public ResetPasswordCommandHandlerTests()
    {
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _cryptographyServiceMock = new Mock<ICryptographyService>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _authenticationDomainServiceMock = new Mock<IAuthenticationDomainService>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new ResetPasswordCommandHandler(
            _jwtTokenServiceMock.Object,
            _cryptographyServiceMock.Object,
            _userRepositoryMock.Object,
            _authenticationDomainServiceMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldResetPasswordSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-reset-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);
        var newPasswordHash = "hashed-NewPassword123!";

        SetupSuccessfulPasswordReset(user, principal, newPasswordHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithMismatchedPasswords_ShouldReturnPasswordMismatchError()
    {
        // Arrange
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "DifferentPassword123!");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Password.Mismatch");

        _jwtTokenServiceMock.Verify(
            x => x.ValidateToken(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithWeakPassword_ShouldReturnPasswordPolicyError()
    {
        // Arrange
        var command = new ResetPasswordCommand(
            "valid-token",
            "weak",
            "weak");

        var policyError = Error.Validation("Auth.WeakPassword", "Password does not meet policy requirements");

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(command.NewPassword))
            .Returns(Result.Failure(policyError));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(policyError);

        _jwtTokenServiceMock.Verify(
            x => x.ValidateToken(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithInvalidToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var command = new ResetPasswordCommand(
            "invalid-token",
            "NewPassword123!",
            "NewPassword123!");

        var tokenError = AuthErrors.InvalidToken();

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(command.NewPassword))
            .Returns(Result.Success());

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Failure<ClaimsPrincipal>(tokenError));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());

        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithTokenMissingUserId_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var command = new ResetPasswordCommand(
            "token-without-userid",
            "NewPassword123!",
            "NewPassword123!");

        var principal = new ClaimsPrincipal(); // No claims

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(command.NewPassword))
            .Returns(Result.Success());

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token-nonexistent-user",
            "NewPassword123!",
            "NewPassword123!");

        var principal = CreateClaimsPrincipal(userId);

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(command.NewPassword))
            .Returns(Result.Success());

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithInactiveUser_ShouldReturnCannotResetPasswordError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        user.Deactivate();

        var principal = CreateClaimsPrincipal(userId);

        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(command.NewPassword))
            .Returns(Result.Success());

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldValidatePasswordPolicy()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);

        SetupSuccessfulPasswordReset(user, principal, "hashedPassword");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _authenticationDomainServiceMock.Verify(
            x => x.ValidateCredentialsPolicy(command.NewPassword),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldValidatePasswordResetEligibility()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);

        SetupSuccessfulPasswordReset(user, principal, "hashedPassword");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _authenticationDomainServiceMock.Verify(
            x => x.ValidatePasswordResetEligibility(user),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldHashNewPassword()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);
        var expectedPasswordHash = "hashed-NewPassword123!";

        SetupSuccessfulPasswordReset(user, principal, expectedPasswordHash);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _cryptographyServiceMock.Verify(
            x => x.HashPassword(user, command.NewPassword),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldUpdateUserPassword()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);
        var newPasswordHash = "hashed-NewPassword123!";
        var oldPasswordHash = user.PasswordHash;

        SetupSuccessfulPasswordReset(user, principal, newPasswordHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.PasswordHash.Should().NotBe(oldPasswordHash);
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ResetPasswordCommand(
            "valid-token",
            "NewPassword123!",
            "NewPassword123!");

        var user = CreateUser(userId);
        var principal = CreateClaimsPrincipal(userId);

        SetupSuccessfulPasswordReset(user, principal, "hashedPassword");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // Helper methods

    private static User CreateUser(Guid userId)
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "oldHashedPassword123");

        var user = userResult.Value;
        user.ConfirmEmail();

        // Set the ID using reflection for testing purposes
        typeof(User)
            .GetProperty(nameof(User.Id))!
            .SetValue(user, userId);

        return user;
    }

    private static ClaimsPrincipal CreateClaimsPrincipal(Guid userId)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        });

        return new ClaimsPrincipal(identity);
    }

    private void SetupSuccessfulPasswordReset(User user, ClaimsPrincipal principal, string newPasswordHash)
    {
        _authenticationDomainServiceMock
            .Setup(x => x.ValidateCredentialsPolicy(It.IsAny<string>()))
            .Returns(Result.Success());

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(It.IsAny<string>()))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _authenticationDomainServiceMock
            .Setup(x => x.ValidatePasswordResetEligibility(user))
            .Returns(Result.Success());

        _cryptographyServiceMock
            .Setup(x => x.HashPassword(user, It.IsAny<string>()))
            .Returns(newPasswordHash);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }
}
