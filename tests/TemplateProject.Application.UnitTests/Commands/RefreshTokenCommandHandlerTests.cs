using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using TemplateProject.Application.Abstractions.Configuration;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.RefreshToken;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for RefreshTokenCommandHandler.
/// Tests token refresh workflow including:
/// - Token validation and expiration checking
/// - Token revocation (one-time use)
/// - New token generation (access and refresh)
/// - User eligibility validation
/// - Error handling for invalid/expired tokens
/// </summary>
public sealed class RefreshTokenCommandHandlerTests
{
    private readonly Mock<ICryptographyService> _cryptographyServiceMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IOptions<JwtOptions>> _jwtOptionsMock;
    private readonly RefreshTokenCommandHandler _handler;

    public RefreshTokenCommandHandlerTests()
    {
        _cryptographyServiceMock = new Mock<ICryptographyService>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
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

        _handler = new RefreshTokenCommandHandler(
            _cryptographyServiceMock.Object,
            _jwtTokenServiceMock.Object,
            _refreshTokensRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _jwtOptionsMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidRefreshToken_ShouldReturnNewAuthenticationResponse()
    {
        // Arrange
        var refreshTokenValue = "valid-refresh-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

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
    public async Task Handle_WithValidRefreshToken_ShouldHashTokenForLookup()
    {
        // Arrange
        var refreshTokenValue = "token-to-hash";
        var expectedHash = "expected-hash";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, expectedHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(expectedHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, expectedHash, storedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _cryptographyServiceMock.Verify(
            x => x.Hash(refreshTokenValue),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithNonExistentToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var refreshTokenValue = "non-existent-token";
        var refreshTokenHash = "hashed-non-existent";
        var command = new RefreshTokenCommand(refreshTokenValue);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    [Fact]
    public async Task Handle_WithExpiredToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var refreshTokenValue = "expired-token";
        var refreshTokenHash = "hashed-expired";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var expiredToken = RefreshToken.Create(
            refreshTokenHash,
            DateTime.UtcNow.AddDays(-1), // Expired yesterday
            user.Id,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1"));
        // User navigation property will be set by EF Core or test setup

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expiredToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    [Fact]
    public async Task Handle_WithRevokedToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var refreshTokenValue = "revoked-token";
        var refreshTokenHash = "hashed-revoked";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var revokedToken = CreateValidRefreshToken(user.Id, refreshTokenHash);
        revokedToken.Revoke("Token revoked for testing");
        // User navigation property will be set by EF Core or test setup

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    [Fact]
    public async Task Handle_WithInactiveUser_ShouldReturnInvalidCredentialsError()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        user.Deactivate(); // Make user inactive

        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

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
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser(confirmEmail: false);

        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidCredentials());
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldRevokeOldToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        storedToken.Revoked.Should().BeTrue();
        storedToken.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldGenerateNewAccessToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var expectedAccessToken = "new-jwt-access-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateAccessToken(It.IsAny<User>()))
            .Returns(expectedAccessToken);

        _jwtTokenServiceMock
            .Setup(x => x.GetExpirationSeconds())
            .Returns(900);

        _cryptographyServiceMock
            .Setup(x => x.GenerateSecureToken())
            .Returns("new-refresh-token-value");

        _cryptographyServiceMock
            .Setup(x => x.Hash("new-refresh-token-value"))
            .Returns("new-refresh-token-hash");

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be(expectedAccessToken);

        _jwtTokenServiceMock.Verify(
            x => x.GenerateAccessToken(It.IsAny<User>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldGenerateNewRefreshToken()
    {
        // Arrange
        var oldRefreshTokenValue = "old-token";
        var oldRefreshTokenHash = "old-hashed-token";
        var newRefreshTokenValue = "new-refresh-token";
        var newRefreshTokenHash = "new-hashed-token";
        var command = new RefreshTokenCommand(oldRefreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, oldRefreshTokenHash);

        SetupSuccessfulTokenRefresh(oldRefreshTokenValue, oldRefreshTokenHash, storedToken);

        _cryptographyServiceMock
            .Setup(x => x.GenerateSecureToken())
            .Returns(newRefreshTokenValue);

        _cryptographyServiceMock
            .Setup(x => x.Hash(newRefreshTokenValue))
            .Returns(newRefreshTokenHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.RefreshToken.Should().Be(newRefreshTokenValue);

        _cryptographyServiceMock.Verify(
            x => x.GenerateSecureToken(),
            Times.Once);

        _cryptographyServiceMock.Verify(
            x => x.Hash(newRefreshTokenValue),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldStoreNewRefreshTokenInRepository()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        RefreshToken? capturedNewToken = null;
        _refreshTokensRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => capturedNewToken = token)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _refreshTokensRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()),
            Times.Once);

        capturedNewToken.Should().NotBeNull();
        // Note: The UserId should match the user from storedToken.User
        capturedNewToken!.Revoked.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldSetCorrectExpirationForNewRefreshToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);
        var expirationDays = 30;

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        _jwtOptionsMock.Setup(x => x.Value).Returns(new JwtOptions
        {
            RefreshTokenExpirationDays = expirationDays,
            SecretKey = "test-secret-key",
            Issuer = "test",
            Audience = "test",
            AccessTokenExpirationMinutes = 15
        });

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        RefreshToken? capturedNewToken = null;
        _refreshTokensRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => capturedNewToken = token)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        capturedNewToken.Should().NotBeNull();
        capturedNewToken!.ExpiresAt.Should().BeCloseTo(
            DateTime.UtcNow.AddDays(expirationDays),
            TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldReturnExpiresIn()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var expectedExpiresIn = 900; // 15 minutes
        var command = new RefreshTokenCommand(refreshTokenValue);

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        _jwtTokenServiceMock
            .Setup(x => x.GetExpirationSeconds())
            .Returns(expectedExpiresIn);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ExpiresIn.Should().Be(expectedExpiresIn);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new RefreshTokenCommand(refreshTokenValue);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var user = CreateValidUser();
        var storedToken = CreateValidRefreshTokenWithUser(user, refreshTokenHash);

        SetupSuccessfulTokenRefresh(refreshTokenValue, refreshTokenHash, storedToken);

        // Act
        var result = await _handler.Handle(command, cancellationToken);

        // Assert
        _refreshTokensRepositoryMock.Verify(
            x => x.GetValidTokenWithUserAsync(refreshTokenHash, cancellationToken),
            Times.Once);

        _refreshTokensRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<RefreshToken>(), cancellationToken),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(cancellationToken),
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

    private static RefreshToken CreateValidRefreshToken(Guid userId, string tokenHash)
    {
        return RefreshToken.Create(
            tokenHash,
            DateTime.UtcNow.AddDays(30),
            userId,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1"));
    }

    private static RefreshToken CreateValidRefreshTokenWithUser(User user, string tokenHash)
    {
        return RefreshToken.CreateForTesting(
            tokenHash,
            DateTime.UtcNow.AddDays(30),
            user,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1"));
    }

    private void SetupSuccessfulTokenRefresh(string tokenValue, string tokenHash, RefreshToken storedToken)
    {
        _cryptographyServiceMock
            .Setup(x => x.Hash(tokenValue))
            .Returns(tokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidTokenWithUserAsync(tokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateAccessToken(It.IsAny<User>()))
            .Returns("jwt-access-token");

        _jwtTokenServiceMock
            .Setup(x => x.GetExpirationSeconds())
            .Returns(900);

        _cryptographyServiceMock
            .Setup(x => x.GenerateSecureToken())
            .Returns("new-refresh-token-value");

        _cryptographyServiceMock
            .Setup(x => x.Hash("new-refresh-token-value"))
            .Returns("new-refresh-token-hash");

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }
}
