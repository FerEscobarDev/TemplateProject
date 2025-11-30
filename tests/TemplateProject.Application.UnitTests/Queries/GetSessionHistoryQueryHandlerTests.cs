using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Sessions.Queries;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetSessionHistoryQueryHandler.
/// Tests session history retrieval with filtering and pagination including:
/// - Successful session history with active and revoked sessions
/// - Pagination support (page number and page size)
/// - Filter by active sessions
/// - Filter by revoked sessions
/// - Combined filters
/// - Session ordering by creation date descending
/// - Revoked session information
/// - User not found error handling
/// </summary>
public sealed class GetSessionHistoryQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
    private readonly GetSessionHistoryQueryHandler _handler;

    public GetSessionHistoryQueryHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
        _handler = new GetSessionHistoryQueryHandler(
            _userRepositoryMock.Object,
            _refreshTokensRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldReturnSessionHistoryResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var refreshToken = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { refreshToken });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.UserEmail.Should().Be("john@example.com");
        result.Value.UserName.Should().Be("John Doe");
        result.Value.TotalSessions.Should().Be(1);
        result.Value.Sessions.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));

        _refreshTokensRepositoryMock.Verify(
            x => x.GetByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithPagination_ShouldReturnPaginatedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId, PageNumber: 1, PageSize: 2);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessions = new List<RefreshToken>();

        for (int i = 0; i < 5; i++)
        {
            var sessionMetadata = SessionMetadata.CreateNew($"192.168.1.{i}", "New York");
            sessions.Add(CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata));
        }

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(5);
        result.Value.Sessions.Should().HaveCount(2); // Only 2 per page
    }

    [Fact]
    public async Task Handle_WithSecondPage_ShouldReturnNextPageResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId, PageNumber: 2, PageSize: 2);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessions = new List<RefreshToken>();

        for (int i = 0; i < 5; i++)
        {
            var sessionMetadata = SessionMetadata.CreateNew($"192.168.1.{i}", "New York");
            sessions.Add(CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata));
        }

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(5);
        result.Value.Sessions.Should().HaveCount(2); // Page 2 with 2 items
    }

    [Fact]
    public async Task Handle_WithIncludeActiveFalse_ShouldExcludeActiveSessions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId, IncludeActive: false);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        var activeSessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var activeSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, activeSessionMetadata);

        var revokedSessionMetadata = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");
        var revokedSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, revokedSessionMetadata);
        revokedSession.Revoke("Manual revocation");

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { activeSession, revokedSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(1);
        result.Value.Sessions.Should().HaveCount(1);
        result.Value.Sessions.First().WasRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithIncludeRevokedFalse_ShouldExcludeRevokedSessions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId, IncludeRevoked: false);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        var activeSessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var activeSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, activeSessionMetadata);

        var revokedSessionMetadata = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");
        var revokedSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, revokedSessionMetadata);
        revokedSession.Revoke("Manual revocation");

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { activeSession, revokedSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(1);
        result.Value.Sessions.Should().HaveCount(1);
        result.Value.Sessions.First().IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithRevokedSession_ShouldIncludeRevokedInformation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var revokedSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata);
        revokedSession.Revoke("Security reasons");

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { revokedSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var session = result.Value.Sessions.First();
        session.WasRevoked.Should().BeTrue();
        session.RevokedAt.Should().NotBeNull();
        session.RevokedReason.Should().Be("Security reasons");
        session.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithMixedSessions_ShouldReturnBothActiveAndRevoked()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId, IncludeActive: true, IncludeRevoked: true);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        var activeSessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var activeSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, activeSessionMetadata);

        var revokedSessionMetadata = SessionMetadata.CreateNew("192.168.1.2", "Los Angeles");
        var revokedSession = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, revokedSessionMetadata);
        revokedSession.Revoke("Manual revocation");

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { activeSession, revokedSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(2);
        result.Value.Sessions.Should().Contain(s => s.IsActive);
        result.Value.Sessions.Should().Contain(s => s.WasRevoked);
    }

    [Fact]
    public async Task Handle_WithNoSessions_ShouldReturnEmptyHistory()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken>());

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(0);
        result.Value.Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);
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
    public async Task Handle_WithDefaultPagination_ShouldUseDefaultPageSizeOf20()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId); // Default PageNumber=1, PageSize=20

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessions = new List<RefreshToken>();

        // Create 25 sessions
        for (int i = 0; i < 25; i++)
        {
            var sessionMetadata = SessionMetadata.CreateNew($"192.168.1.{i}", "New York");
            sessions.Add(CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata));
        }

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TotalSessions.Should().Be(25);
        result.Value.Sessions.Should().HaveCount(20); // Default page size
    }

    [Fact]
    public async Task Handle_WithExpiredButNotRevokedSession_ShouldIncludeSessionDuration()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;
        var sessionMetadata = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var expiredSession = CreateExpiredRefreshToken(userId, deviceInfo, sessionMetadata);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { expiredSession });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var session = result.Value.Sessions.First();
        session.SessionDuration.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithSessions_ShouldOrderByCreatedAtDescending()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetSessionHistoryQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var deviceInfo = DeviceInfo.Create("Desktop", "Windows 11", "Chrome", "Mozilla/5.0").Value;

        // Create sessions with clearly different creation times (most recent first in expected order)
        var sessions = new List<RefreshToken>();

        // Session 1: Created 3 days ago (oldest)
        var sessionMetadata1 = SessionMetadata.CreateNew("192.168.1.1", "New York");
        var session1 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata1);
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.CreatedAt))!
            .SetValue(session1, DateTime.UtcNow.AddDays(-3));
        sessions.Add(session1);

        // Session 2: Created 2 days ago (middle)
        var sessionMetadata2 = SessionMetadata.CreateNew("192.168.1.2", "New York");
        var session2 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata2);
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.CreatedAt))!
            .SetValue(session2, DateTime.UtcNow.AddDays(-2));
        sessions.Add(session2);

        // Session 3: Created 1 day ago (newest)
        var sessionMetadata3 = SessionMetadata.CreateNew("192.168.1.3", "New York");
        var session3 = CreateRefreshToken(Guid.NewGuid(), userId, deviceInfo, sessionMetadata3);
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.CreatedAt))!
            .SetValue(session3, DateTime.UtcNow.AddDays(-1));
        sessions.Add(session3);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sessions);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Sessions.Should().HaveCount(3);

        // Verify ordering (most recent first) - should be session3, session2, session1
        var sessionIPs = result.Value.Sessions.Select(s => s.IPAddress).ToList();
        sessionIPs[0].Should().Be("192.168.1.3"); // Newest (1 day ago)
        sessionIPs[1].Should().Be("192.168.1.2"); // Middle (2 days ago)
        sessionIPs[2].Should().Be("192.168.1.1"); // Oldest (3 days ago)

        // Also verify dates are in descending order
        var createdDates = result.Value.Sessions.Select(s => s.CreatedAt).ToList();
        createdDates.Should().BeInDescendingOrder();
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

    private static RefreshToken CreateExpiredRefreshToken(
        Guid userId,
        DeviceInfo deviceInfo,
        SessionMetadata sessionMetadata)
    {
        var token = RefreshToken.Create(
            "tokenHash123",
            DateTime.UtcNow.AddDays(-1), // Expired
            userId,
            deviceInfo,
            sessionMetadata);

        return token;
    }
}
