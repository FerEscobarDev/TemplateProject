using System.Security.Claims;
using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.ConfirmEmail;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for ConfirmEmailCommandHandler.
/// Tests email confirmation workflow including:
/// - JWT token validation
/// - User retrieval from token claims
/// - Email confirmation business logic
/// - Database persistence
/// - Error handling for invalid tokens
/// - Idempotency (already confirmed emails)
/// </summary>
public sealed class ConfirmEmailCommandHandlerTests
{
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ConfirmEmailCommandHandler _handler;

    public ConfirmEmailCommandHandlerTests()
    {
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _userRepositoryMock = new Mock<IUserRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new ConfirmEmailCommandHandler(
            _jwtTokenServiceMock.Object,
            _userRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldConfirmEmailSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-jwt-token");
        var user = CreateUser(userId, emailConfirmed: false);

        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidToken_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var command = new ConfirmEmailCommand("invalid-token");
        var tokenError = AuthErrors.InvalidToken();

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

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithTokenMissingUserId_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var command = new ConfirmEmailCommand("token-without-userid");
        var principal = new ClaimsPrincipal(); // No claims

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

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
    public async Task Handle_WithTokenContainingInvalidGuid_ShouldReturnInvalidTokenError()
    {
        // Arrange
        var command = new ConfirmEmailCommand("token-with-invalid-guid");
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "not-a-valid-guid")
        });
        var principal = new ClaimsPrincipal(identity);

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
        var command = new ConfirmEmailCommand("valid-token-nonexistent-user");
        var principal = CreateClaimsPrincipal(userId);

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
    public async Task Handle_WithAlreadyConfirmedEmail_ShouldReturnSuccessWithoutChanges()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-token");
        var user = CreateUser(userId, emailConfirmed: true);

        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldValidateTokenUsingJwtService()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("test-token");
        var user = CreateUser(userId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _jwtTokenServiceMock.Verify(
            x => x.ValidateToken(command.Token),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldExtractUserIdFromClaims()
    {
        // Arrange
        var expectedUserId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("token-with-userid");
        var user = CreateUser(expectedUserId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(expectedUserId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(expectedUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(expectedUserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldCallConfirmEmailOnUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-token");
        var user = CreateUser(userId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-token");
        var user = CreateUser(userId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-token");
        var user = CreateUser(userId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(userId);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        await _handler.Handle(command, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(userId, cancellationToken),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public async Task Handle_WithEmptyToken_ShouldReturnInvalidTokenError(string? emptyToken)
    {
        // Arrange
        var command = new ConfirmEmailCommand(emptyToken!);
        var tokenError = AuthErrors.InvalidToken();

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(It.IsAny<string>()))
            .Returns(Result.Failure<ClaimsPrincipal>(tokenError));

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
        var command = new ConfirmEmailCommand("expired-token");
        var tokenError = AuthErrors.InvalidToken();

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
    public async Task Handle_WithValidToken_ShouldRaiseUserEmailConfirmedDomainEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new ConfirmEmailCommand("valid-jwt-token");
        var user = CreateUser(userId, emailConfirmed: false);
        var principal = CreateClaimsPrincipal(userId);

        _jwtTokenServiceMock
            .Setup(x => x.ValidateToken(command.Token))
            .Returns(Result.Success(principal));

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();

        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().ContainSingle(e => e is UserEmailConfirmedDomainEvent);

        var confirmedEvent = domainEvents.OfType<UserEmailConfirmedDomainEvent>().Single();
        confirmedEvent.UserId.Should().Be(userId);
        confirmedEvent.Email.Should().Be(user.Email.Value);
    }

    // Helper methods

    private static User CreateUser(Guid userId, bool emailConfirmed)
    {
        var userResult = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "hashedPassword123");

        var user = userResult.Value;

        if (emailConfirmed)
        {
            user.ConfirmEmail();
        }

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
}
