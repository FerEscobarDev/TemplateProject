using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Sessions.Queries;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetActiveSessionsQueryHandler.
/// Tests active session retrieval including:
/// - Successful active sessions list with device and location information
/// - Current session identification
/// - Session ordering by last activity
/// - Session duration and inactivity calculation
/// - User not found error handling
/// - Empty active sessions list
/// </summary>
public sealed class GetActiveSessionsQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
    private readonly GetActiveSessionsQueryHandler _handler;

    public GetActiveSessionsQueryHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
        _handler = new GetActiveSessionsQueryHandler(
            _userRepositoryMock.Object,
            _refreshTokensRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldReturnActiveSessionsResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var refreshToken = CreateRefreshToken(sessionId, userId, deviceInfo, sessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { refreshToken });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.UserEmail.Should().Be("john@example.com");
        result.Value.UserName.Should().Be("John Doe");
        result.Value.TotalActiveSessions.Should().Be(1);
        result.Value.Sessions.Should().HaveCount(1);

        var session = result.Value.Sessions.First();
        session.SessionId.Should().Be(sessionId);
        session.DeviceType.Should().Be("Desktop");
        session.OS.Should().Be("Windows 11");
        session.Browser.Should().Be("Chrome");
        session.IPAddress.Should().Be("192.168.1.1");
        session.Location.Should().Be("New York");
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));

        _refreshTokensRepositoryMock.Verify(
            x => x.GetActiveByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithCurrentSessionId_ShouldMarkCurrentSession()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var currentSessionId = Guid.NewGuid();
        var otherSessionId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, currentSessionId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo1 = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var deviceInfo2 = DeviceInfo.Create("Mobile", "iOS 17", "Safari", "Mozilla/5.0").Value;
        var sessionMetadata1 = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var sessionMetadata2 = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");

        var currentSession = CreateRefreshToken(currentSessionId, userId, deviceInfo1, sessionMetadata1);
        var otherSession = CreateRefreshToken(otherSessionId, userId, deviceInfo2, sessionMetadata2);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { currentSession, otherSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Sessions.Should().HaveCount(2);
        result.Value.Sessions.Should().Contain(s => s.SessionId == currentSessionId && s.IsCurrentSession);
        result.Value.Sessions.Should().Contain(s => s.SessionId == otherSessionId && !s.IsCurrentSession);
    }

    [Fact]
    public async Task Handle_WithMultipleSessions_ShouldReturnAllActiveSessions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo1 = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var deviceInfo2 = DeviceInfo.Create("Mobile", "iOS 17", "Safari", "Mozilla/5.0").Value;
        var deviceInfo3 = DeviceInfo.Create("Tablet", "Android 14", "Firefox", "Mozilla/5.0").Value;

        var sessionMetadata1 = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var sessionMetadata2 = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");
        var sessionMetadata3 = SessionMetadata.CreateNew("192.168.1.3", "Chicago");

        var session1 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo1, sessionMetadata1);
        var session2 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo2, sessionMetadata2);
        var session3 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo3, sessionMetadata3);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { session1, session2, session3 });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalActiveSessions.Should().Be(3);
        result.Value.Sessions.Should().HaveCount(3);
    }

    [Fact]
    public async Task Handle_WithNoActiveSessions_ShouldReturnEmptySessionsList()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken>());

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalActiveSessions.Should().Be(0);
        result.Value.Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithSessions_ShouldOrderByLastActivityDescending()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        // Create sessions with different last activity times
        var oldSessionMetadata = SessionMetadata.Create("192.168.1.1", "New York",
            DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-3)).Value;
        var recentSessionMetadata = SessionMetadata.Create("192.168.1.2", "Los Angeles",
            DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddHours(-1)).Value;

        var oldSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, oldSessionMetadata);
        var recentSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, recentSessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { oldSession, recentSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Sessions.Should().HaveCount(2);
        // Most recent session should be first
        result.Value.Sessions.First().IPAddress.Should().Be("192.168.1.2");
        result.Value.Sessions.Last().IPAddress.Should().Be("192.168.1.1");
    }

    [Fact]
    public async Task Handle_WithSessions_ShouldIncludeSessionDurationAndInactivity()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        // Create session with activity history (created 1 hour ago, last activity 5 minutes ago)
        var sessionMetadata = SessionMetadata.Create(
            "192.168.1.1",
            "New York",
            lastActivity: DateTime.UtcNow.AddMinutes(-5),
            createdAt: DateTime.UtcNow.AddHours(-1)).Value;

        var refreshToken = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { refreshToken });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var session = result.Value.Sessions.First();

        // Session duration = LastActivity - CreatedAt = ~55 minutes
        session.SessionDuration.Should().BeGreaterThan(TimeSpan.FromMinutes(50));
        session.SessionDuration.Should().BeLessThan(TimeSpan.FromMinutes(60));

        // Inactivity = UtcNow - LastActivity = ~5 minutes
        session.InactivityDuration.Should().BeGreaterThan(TimeSpan.FromMinutes(4));
        session.InactivityDuration.Should().BeLessThan(TimeSpan.FromMinutes(6));
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        await _handler.Handle(query, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(userId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithVariousDeviceTypes_ShouldReturnCorrectDeviceInfo()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var desktopDevice = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var mobileDevice = DeviceInfo.Create("Mobile", "iOS 17", "Safari", "AppleWebKit").Value;

        var sessionMetadata1 = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var sessionMetadata2 = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");

        var desktopSession = CreateRefreshToken(Guid.NewGuid(), userId, desktopDevice, sessionMetadata1);
        var mobileSession = CreateRefreshToken(Guid.NewGuid(), userId, mobileDevice, sessionMetadata2);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { desktopSession, mobileSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Sessions.Should().Contain(s => s.DeviceType == "Desktop" && s.OS == "Windows 11");
        result.Value.Sessions.Should().Contain(s => s.DeviceType == "Mobile" && s.OS == "iOS 17");
    }

    [Fact]
    public async Task Handle_WithSessionWithoutLocation_ShouldReturnUnknownLocation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetActiveSessionsQuery(userId, null);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessionMetadata = SessionMetadata.CreateNew("192.168.1.1", null);
        var refreshToken = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { refreshToken });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var session = result.Value.Sessions.First();
        session.Location.Should().Be("Unknown Location");
    }

    // Helper methods

    private static User CreateUser(string firstName, string lastName, string username, string email)
    {
        var userResult = User.Create(firstName, lastName, username, email, "hashedPassword123");
        return userResult.Value;
    }

    private static void SetUserIdViaReflection(User user, Guid userId)
    {
        typeof(User)
            .GetProperty(nameof(User.Id))!
            .SetValue(user, userId);
    }

    private static RefreshToken CreateRefreshToken(
        Guid id,
        Guid userId,
        DeviceInfo deviceInfo,
        SessionMetadata sessionMetadata)
    {
        var token = RefreshToken.Create(
            "tokenHash123",
            DateTime.UtcNow.AddDays(7),
            userId,
            deviceInfo,
            sessionMetadata);

        // Set ID via reflection
        typeof(RefreshToken)
            .GetProperty(nameof(RefreshToken.Id))!
            .SetValue(token, id);

        return token;
    }
}
