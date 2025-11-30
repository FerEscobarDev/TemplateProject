using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.ResendConfirmEmail;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for ResendConfirmationEmailCommandHandler.
/// Tests email confirmation resend workflow including:
/// - Token generation
/// - Email sending
/// - Security considerations (always returns success even for non-existent users)
/// </summary>
public sealed class ResendConfirmationEmailCommandHandlerTests
{
    private readonly Mock<IAuthEmailSender> _authEmailSenderMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly ResendConfirmationEmailCommandHandler _handler;

    public ResendConfirmationEmailCommandHandlerTests()
    {
        _authEmailSenderMock = new Mock<IAuthEmailSender>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _configurationMock = new Mock<IConfiguration>();
        _userRepositoryMock = new Mock<IUserRepository>();

        _handler = new ResendConfirmationEmailCommandHandler(
            _authEmailSenderMock.Object,
            _jwtTokenServiceMock.Object,
            _configurationMock.Object,
            _userRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldSendConfirmationEmail()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("user@example.com");
        var user = CreateValidUser(confirmEmail: false);
        var expectedToken = "confirmation-token";
        var frontendBaseUrl = "http://localhost:3000";
        var expectedLink = $"{frontendBaseUrl}/confirm-email?token={expectedToken}";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(expectedToken);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(user, user.Email, expectedLink))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(user, user.Email, expectedLink),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldGenerateConfirmationToken()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("user@example.com");
        var user = CreateValidUser(confirmEmail: false);
        var expectedToken = "new-token-12345";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(expectedToken);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(user),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldConstructCorrectLink()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("user@example.com");
        var user = CreateValidUser(confirmEmail: false);
        var token = "abc123";
        var frontendBaseUrl = "https://myapp.com";
        var expectedLink = $"{frontendBaseUrl}/confirm-email?token={token}";

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(token);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(user, user.Email, expectedLink))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(user, user.Email, expectedLink),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnSuccessWithoutSendingEmail()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("nonexistent@example.com");

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        // Should not send email for non-existent user (security: don't reveal user existence)
        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);

        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(It.IsAny<User>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithUsername_ShouldLookupUserByUsername()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("testuser");
        var user = CreateValidUser(confirmEmail: false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync("testuser", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.GetByEmailOrUsernameAsync("testuser", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithAlreadyConfirmedUser_ShouldStillSendEmail()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("confirmed@example.com");
        var user = CreateValidUser(confirmEmail: true); // Already confirmed

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        // Still sends email even if already confirmed (idempotent operation)
        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var command = new ResendConfirmationEmailCommand("user@example.com");
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var user = CreateValidUser(confirmEmail: false);

        _userRepositoryMock
            .Setup(x => x.GetByEmailOrUsernameAsync(command.Email, cancellationToken))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByEmailOrUsernameAsync(command.Email, cancellationToken),
            Times.Once);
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
}
