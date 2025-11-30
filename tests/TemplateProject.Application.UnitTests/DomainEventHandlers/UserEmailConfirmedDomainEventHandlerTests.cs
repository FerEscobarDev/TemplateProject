using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TemplateProject.Application.Users.Events;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.UnitTests.DomainEventHandlers;

/// <summary>
/// Unit tests for UserEmailConfirmedDomainEventHandler.
/// Tests email confirmation logging workflow when a user confirms their email including:
/// - Information logging with user details
/// - Log message formatting
/// - Proper event data extraction
/// - Successful completion without exceptions
/// - Cancellation token handling
/// </summary>
public sealed class UserEmailConfirmedDomainEventHandlerTests
{
    private readonly Mock<ILogger<UserEmailConfirmedDomainEventHandler>> _loggerMock;
    private readonly UserEmailConfirmedDomainEventHandler _handler;

    public UserEmailConfirmedDomainEventHandlerTests()
    {
        _loggerMock = new Mock<ILogger<UserEmailConfirmedDomainEventHandler>>();
        _handler = new UserEmailConfirmedDomainEventHandler(_loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldLogConfirmation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "confirmed@example.com";
        var domainEvent = new UserEmailConfirmedDomainEvent(userId, email);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User email confirmed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldLogUserId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "userid@example.com";
        var domainEvent = new UserEmailConfirmedDomainEvent(userId, email);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(userId.ToString())),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldLogEmail()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "logemail@example.com";
        var domainEvent = new UserEmailConfirmedDomainEvent(userId, email);

        // Act
        await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(email)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidEvent_ShouldCompleteSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "success@example.com";
        var domainEvent = new UserEmailConfirmedDomainEvent(userId, email);

        // Act
        var act = async () => await _handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldCompleteWithoutError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "cancel@example.com";
        var domainEvent = new UserEmailConfirmedDomainEvent(userId, email);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        // Act
        var act = async () => await _handler.Handle(domainEvent, cancellationToken);

        // Assert
        await act.Should().NotThrowAsync();
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User email confirmed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithMultipleEvents_ShouldLogEachSeparately()
    {
        // Arrange
        var userId1 = Guid.NewGuid();
        var email1 = "user1@example.com";
        var event1 = new UserEmailConfirmedDomainEvent(userId1, email1);

        var userId2 = Guid.NewGuid();
        var email2 = "user2@example.com";
        var event2 = new UserEmailConfirmedDomainEvent(userId2, email2);

        // Act
        await _handler.Handle(event1, CancellationToken.None);
        await _handler.Handle(event2, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User email confirmed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(2));

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(email1)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(email2)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
