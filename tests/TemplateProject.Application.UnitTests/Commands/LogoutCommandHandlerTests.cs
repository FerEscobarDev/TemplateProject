using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Logout;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for LogoutCommandHandler.
/// Tests logout workflow including:
/// - Token revocation
/// - Invalid token handling
/// - Database persistence
/// </summary>
public sealed class LogoutCommandHandlerTests
{
    private readonly Mock<ICryptographyService> _cryptographyServiceMock;
    private readonly Mock<IRefreshTokensRepository> _refreshTokensRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly LogoutCommandHandler _handler;

    public LogoutCommandHandlerTests()
    {
        _cryptographyServiceMock = new Mock<ICryptographyService>();
        _refreshTokensRepositoryMock = new Mock<IRefreshTokensRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new LogoutCommandHandler(
            _cryptographyServiceMock.Object,
            _refreshTokensRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidRefreshToken_ShouldReturnSuccess()
    {
        // Arrange
        var refreshTokenValue = "valid-refresh-token";
        var refreshTokenHash = "hashed-token";
        var command = new LogoutCommand(refreshTokenValue);

        var storedToken = CreateValidRefreshToken(refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldHashTokenForLookup()
    {
        // Arrange
        var refreshTokenValue = "token-to-hash";
        var expectedHash = "expected-hash";
        var command = new LogoutCommand(refreshTokenValue);

        var storedToken = CreateValidRefreshToken(expectedHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(expectedHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(expectedHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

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
        var command = new LogoutCommand(refreshTokenValue);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldRevokeToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new LogoutCommand(refreshTokenValue);

        var storedToken = CreateValidRefreshToken(refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        storedToken.Revoked.Should().BeTrue();
        storedToken.RevokedAt.Should().NotBeNull();
        storedToken.RevokedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new LogoutCommand(refreshTokenValue);

        var storedToken = CreateValidRefreshToken(refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync(storedToken);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var refreshTokenValue = "valid-token";
        var refreshTokenHash = "hashed-token";
        var command = new LogoutCommand(refreshTokenValue);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var storedToken = CreateValidRefreshToken(refreshTokenHash);

        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, cancellationToken))
            .ReturnsAsync(storedToken);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, cancellationToken);

        // Assert
        _refreshTokensRepositoryMock.Verify(
            x => x.GetValidByHashAsync(refreshTokenHash, cancellationToken),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithAlreadyRevokedToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var refreshTokenValue = "revoked-token";
        var refreshTokenHash = "hashed-revoked";
        var command = new LogoutCommand(refreshTokenValue);

        // GetValidByHashAsync should return null for already revoked tokens
        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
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
        var command = new LogoutCommand(refreshTokenValue);

        // GetValidByHashAsync should return null for expired tokens
        _cryptographyServiceMock
            .Setup(x => x.Hash(refreshTokenValue))
            .Returns(refreshTokenHash);

        _refreshTokensRepositoryMock
            .Setup(x => x.GetValidByHashAsync(refreshTokenHash, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(AuthErrors.InvalidToken());
    }

    // Helper methods

    private static RefreshToken CreateValidRefreshToken(string tokenHash)
    {
        return RefreshToken.Create(
            tokenHash,
            DateTime.UtcNow.AddDays(30),
            Guid.NewGuid(),
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1"));
    }
}
