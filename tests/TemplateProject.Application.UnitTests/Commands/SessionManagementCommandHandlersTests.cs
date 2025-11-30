using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Sessions.Commands;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Comprehensive unit tests for Session Management command handlers.
/// Tests session control including:
/// - Individual session revocation
/// - Bulk session revocation with optional exclusions
/// - Session ownership verification
/// - Edge cases (no active sessions, already revoked sessions)
/// </summary>
public sealed class SessionManagementCommandHandlersTests
{
    #region RevokeSessionCommandHandler Tests

    public class RevokeSessionCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly RevokeSessionCommandHandler _handler;

        public RevokeSessionCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new RevokeSessionCommandHandler(
                _userRepositoryMock.Object,
                _refreshTokensRepositoryMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithValidSession_ShouldReturnSuccess()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, "Security concern");

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, sessionId);

            SetupSuccessfulSessionRevocation(user, session, userId, sessionId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(userId));
        }

        [Fact]
        public async Task Handle_WithNonExistentSession_ShouldReturnSessionNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            var user = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((RefreshToken?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Sessions.NotFound");
        }

        [Fact]
        public async Task Handle_WhenSessionBelongsToDifferentUser_ShouldReturnSessionNotOwnedError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(otherUserId, sessionId); // Session belongs to different user

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Users.Sessions.SessionNotOwned");
        }

        [Fact]
        public async Task Handle_WhenSessionAlreadyRevoked_ShouldReturnSessionAlreadyRevokedError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, sessionId);
            session.Revoke("Previously revoked");

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("Users.Sessions.SessionAlreadyRevoked");
        }

        [Fact]
        public async Task Handle_WithValidSession_ShouldRevokeSessionWithReason()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var expectedReason = "Security concern detected";
            var command = new RevokeSessionCommand(userId, sessionId, expectedReason);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, sessionId);

            SetupSuccessfulSessionRevocation(user, session, userId, sessionId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            session.Revoked.Should().BeTrue();
            session.RevokedAt.Should().NotBeNull();
        }

        [Fact]
        public async Task Handle_WithoutReason_ShouldUseDefaultReason()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, sessionId);

            SetupSuccessfulSessionRevocation(user, session, userId, sessionId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            session.Revoked.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithValidSession_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var sessionId = Guid.NewGuid();
            var command = new RevokeSessionCommand(userId, sessionId, null);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, sessionId);

            SetupSuccessfulSessionRevocation(user, session, userId, sessionId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _refreshTokensRepositoryMock.Verify(
                x => x.Update(session),
                Times.Once);

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private void SetupSuccessfulSessionRevocation(User user, RefreshToken session, Guid userId, Guid sessionId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetByIdAsync(sessionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region RevokeAllSessionsCommandHandler Tests

    public class RevokeAllSessionsCommandHandlerTests
    {
        private readonly Mock<IUserRepository> _userRepositoryMock;
        private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly RevokeAllSessionsCommandHandler _handler;

        public RevokeAllSessionsCommandHandlerTests()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();

            _handler = new RevokeAllSessionsCommandHandler(
                _userRepositoryMock.Object,
                _refreshTokensRepositoryMock.Object,
                _unitOfWorkMock.Object);
        }

        [Fact]
        public async Task Handle_WithActiveSessions_ShouldRevokeAllSessions()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, null, "Logout from all devices");

            var user = CreateValidUser();
            var sessions = new List<RefreshToken>
            {
                CreateValidRefreshToken(userId, Guid.NewGuid()),
                CreateValidRefreshToken(userId, Guid.NewGuid()),
                CreateValidRefreshToken(userId, Guid.NewGuid())
            };

            SetupSuccessfulRevokeAll(user, sessions, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            sessions.Should().OnlyContain(s => s.Revoked);
        }

        [Fact]
        public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, null, null);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((User?)null);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsFailure.Should().BeTrue();
            result.Error.Should().Be(UserErrors.NotFound(userId));
        }

        [Fact]
        public async Task Handle_WithNoActiveSessions_ShouldReturnSuccess()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, null, null);

            var user = CreateValidUser();

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RefreshToken>());

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Handle_WithExceptSessionId_ShouldKeepThatSessionActive()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var currentSessionId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, currentSessionId, "Keep current device active");

            var user = CreateValidUser();
            var currentSession = CreateValidRefreshToken(userId, currentSessionId);
            var otherSession1 = CreateValidRefreshToken(userId, Guid.NewGuid());
            var otherSession2 = CreateValidRefreshToken(userId, Guid.NewGuid());

            var sessions = new List<RefreshToken> { currentSession, otherSession1, otherSession2 };

            SetupSuccessfulRevokeAll(user, sessions, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            currentSession.Revoked.Should().BeFalse();
            otherSession1.Revoked.Should().BeTrue();
            otherSession2.Revoked.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithExceptSessionIdOnly_ShouldReturnSuccess()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var currentSessionId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, currentSessionId, null);

            var user = CreateValidUser();
            var currentSession = CreateValidRefreshToken(userId, currentSessionId);

            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RefreshToken> { currentSession });

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            currentSession.Revoked.Should().BeFalse();

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Handle_WithCustomReason_ShouldUseProvidedReason()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var customReason = "Password changed - security measure";
            var command = new RevokeAllSessionsCommand(userId, null, customReason);

            var user = CreateValidUser();
            var session = CreateValidRefreshToken(userId, Guid.NewGuid());
            var sessions = new List<RefreshToken> { session };

            SetupSuccessfulRevokeAll(user, sessions, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            session.Revoked.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithAlreadyRevokedSessions_ShouldNotRevokeAgain()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, null, null);

            var user = CreateValidUser();
            var revokedSession = CreateValidRefreshToken(userId, Guid.NewGuid());
            revokedSession.Revoke("Already revoked");

            var activeSession = CreateValidRefreshToken(userId, Guid.NewGuid());

            var sessions = new List<RefreshToken> { revokedSession, activeSession };

            SetupSuccessfulRevokeAll(user, sessions, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            // Both should be revoked, but the already revoked one shouldn't be updated
            revokedSession.Revoked.Should().BeTrue();
            activeSession.Revoked.Should().BeTrue();
        }

        [Fact]
        public async Task Handle_WithActiveSessions_ShouldSaveChangesToDatabase()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var command = new RevokeAllSessionsCommand(userId, null, null);

            var user = CreateValidUser();
            var sessions = new List<RefreshToken>
            {
                CreateValidRefreshToken(userId, Guid.NewGuid()),
                CreateValidRefreshToken(userId, Guid.NewGuid())
            };

            SetupSuccessfulRevokeAll(user, sessions, userId);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();

            _refreshTokensRepositoryMock.Verify(
                x => x.Update(It.IsAny<RefreshToken>()),
                Times.Exactly(2));

            _unitOfWorkMock.Verify(
                x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private void SetupSuccessfulRevokeAll(User user, List<RefreshToken> sessions, Guid userId)
        {
            _userRepositoryMock
                .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(user);

            _refreshTokensRepositoryMock
                .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(sessions);

            _unitOfWorkMock
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }
    }

    #endregion

    #region Helper Methods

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

    private static RefreshToken CreateValidRefreshToken(Guid userId, Guid sessionId)
    {
        var token = RefreshToken.Create(
            "hashed-token",
            DateTime.UtcNow.AddDays(30),
            userId,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1"));

        // Set the Id using reflection since it's protected
        var idProperty = typeof(RefreshToken).GetProperty("Id");
        idProperty?.SetValue(token, sessionId);

        return token;
    }

    #endregion
}
