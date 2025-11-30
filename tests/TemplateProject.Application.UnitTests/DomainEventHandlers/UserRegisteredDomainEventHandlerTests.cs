using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Events;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.UnitTests.DomainEventHandlers;

/// <summary>
/// Unit tests for UserRegisteredDomainEventHandler.
/// Tests email confirmation sending workflow when a user registers including:
/// - User retrieval from repository
/// - Email confirmation token generation
/// - Confirmation link creation with frontend URL
/// - Email sending via AuthEmailSender
/// - Error handling for missing users
/// - Cancellation token propagation
/// </summary>
public sealed class UserRegisteredDomainEventHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IAuthEmailSender> _authEmailSenderMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly UserRegisteredDomainEventHandler _handler;

    public UserRegisteredDomainEventHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _authEmailSenderMock = new Mock<IAuthEmailSender>();
        _configurationMock = new Mock<IConfiguration>();

        _handler = new UserRegisteredDomainEventHandler(
            _userRepositoryMock.Object,
            _jwtTokenServiceMock.Object,
            _authEmailSenderMock.Object,
            _configurationMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldSendConfirmationEmail()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "John", "Doe");
        var user = CreateUser(userId, email);
        var token = "generated-jwt-token";
        var frontendBaseUrl = "http://localhost:3000";
        var expectedConfirmationLink = $"{frontendBaseUrl}/confirm-email?token={token}";

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(token);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                user,
                email,
                expectedConfirmationLink),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldGenerateConfirmationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "tokentest@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Jane", "Smith");
        var user = CreateUser(userId, email);
        var expectedToken = "email-confirmation-jwt";

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(expectedToken);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(user),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldRetrieveUserFromRepository()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "retrieve@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Bob", "Wilson");
        var user = CreateUser(userId, email);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ShouldReturnWithoutSendingEmail()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "notfound@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Missing", "User");

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(It.IsAny<User>()),
            Times.Never);

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldCreateCorrectConfirmationLink()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "linktest@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Link", "Tester");
        var user = CreateUser(userId, email);
        var token = "jwt-confirmation-token-123";
        var frontendBaseUrl = "https://frontend.TemplateProject.com";

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns(token);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                user,
                email,
                It.Is<string>(link =>
                    link == $"{frontendBaseUrl}/confirm-email?token={token}")),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldReadFrontendUrlFromConfiguration()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "config@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Config", "Test");
        var user = CreateUser(userId, email);
        var expectedFrontendUrl = "https://TemplateProject-frontend.com";

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(expectedFrontendUrl);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _configurationMock.Verify(
            x => x["Frontend:BaseUrl"],
            Times.Once);

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.Is<string>(link => link.StartsWith(expectedFrontendUrl))),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "cancel@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, email, "Cancel", "Test");
        var user = CreateUser(userId, email);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(userId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldSendEmailToCorrectAddress()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expectedEmail = "correct-recipient@example.com";
        var domainEvent = new UserRegisteredDomainEvent(userId, expectedEmail, "Correct", "Recipient");
        var user = CreateUser(userId, expectedEmail);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(user))
            .Returns("token");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                expectedEmail,
                It.IsAny<string>()),
            Times.Once);
    }

    // Helper methods

    private static User CreateUser(Guid userId, string email)
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            email,
            "hashedPassword123");

        var user = userResult.Value;

        // Set the ID using reflection for testing purposes
        typeof(User)
            .GetProperty(nameof(User.Id))!
            .SetValue(user, userId);

        return user;
    }
}
