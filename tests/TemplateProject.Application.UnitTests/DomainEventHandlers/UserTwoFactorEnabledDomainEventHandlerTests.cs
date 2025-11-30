using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Events;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.UnitTests.DomainEventHandlers;

/// <summary>
/// Unit tests for UserTwoFactorEnabledDomainEventHandler.
/// Tests two-factor authentication notification workflow when a user enables 2FA including:
/// - Security notification email sending
/// - Information logging with user details
/// - Email service interaction
/// - Error handling when email sending fails
/// - Proper event data extraction
/// - Cancellation token handling
/// </summary>
public sealed class UserTwoFactorEnabledDomainEventHandlerTests
{
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Mock<ILogger<UserTwoFactorEnabledDomainEventHandler>> _loggerMock;
    private readonly UserTwoFactorEnabledDomainEventHandler _handler;

    public UserTwoFactorEnabledDomainEventHandlerTests()
    {
        _emailServiceMock = new Mock<IEmailService>();
        _loggerMock = new Mock<ILogger<UserTwoFactorEnabledDomainEventHandler>>();
        _handler = new UserTwoFactorEnabledDomainEventHandler(
            _emailServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldSendSecurityNotification()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "security@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _emailServiceMock.Verify(
            x => x.SendAsync(
                email,
                "Two-Factor Authentication Enabled",
                It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldLogTwoFactorEnabled()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "log2fa@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Two-factor authentication enabled")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldCallEmailServiceOnce()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "once@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _emailServiceMock.Verify(
            x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenEmailServiceFails_ShouldHandleGracefully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "failure@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);
        var emailException = new InvalidOperationException("Email service unavailable");

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ThrowsAsync(emailException);

        // Act
        var act = async () => await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed to send two-factor authentication notification")),
                It.Is<Exception>(ex => ex == emailException),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldIncludeUserDetailsInLog()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "userdetails@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) =>
                    v.ToString()!.Contains(userId.ToString()) &&
                    v.ToString()!.Contains(email)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenEmailSentSuccessfully_ShouldLogSuccess()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "success@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("notification email sent")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldStillProcessEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "cancel@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, cancellationToken);

        // Assert
        _emailServiceMock.Verify(
            x => x.SendAsync(
                email,
                "Two-Factor Authentication Enabled",
                It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldSendEmailWithSecurityWarning()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "warning@example.com";
        var domainEvent = new UserTwoFactorEnabledDomainEvent(userId, email);
        string? capturedBody = null;

        _emailServiceMock
            .Setup(x => x.SendAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Callback<string, string, string>((_, _, body) => capturedBody = body)
            .Returns(Task.CompletedTask);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        capturedBody.Should().NotBeNull();
        capturedBody.Should().Contain("Two-Factor Authentication Enabled");
        capturedBody.Should().Contain("successfully enabled");
        capturedBody.Should().Contain("contact our support team");
    }
}
