using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Register;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Commands;

/// <summary>
/// Unit tests for RegisterUserCommandHandler.
/// Tests user registration workflow including:
/// - Successful user creation
/// - Password hashing
/// - Email confirmation token generation
/// - Email sending
/// - Repository and UnitOfWork interactions
/// - Error handling scenarios
/// </summary>
public sealed class RegisterUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IPasswordHasher<User>> _passwordHasherMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IAuthEmailSender> _authEmailSenderMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly RegisterUserCommandHandler _handler;

    public RegisterUserCommandHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher<User>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _authEmailSenderMock = new Mock<IAuthEmailSender>();
        _configurationMock = new Mock<IConfiguration>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();

        _handler = new RegisterUserCommandHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _unitOfWorkMock.Object,
            _authEmailSenderMock.Object,
            _configurationMock.Object,
            _jwtTokenServiceMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateUserSuccessfully()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "John",
            LastName = "Doe",
            UserName = "johndoe",
            Email = "john.doe@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var passwordHash = "hashedPassword123";
        var expectedToken = "email-confirmation-token";
        var frontendBaseUrl = "http://localhost:3000";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(passwordHash);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns(expectedToken);

        _userRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _authEmailSenderMock
            .Setup(x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();

        _passwordHasherMock.Verify(
            x => x.HashPassword(It.IsAny<User>(), command.Password),
            Times.Once);

        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(It.IsAny<User>()),
            Times.Once);

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                command.Email,
                It.Is<string>(link => link.Contains(expectedToken))),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldHashPassword()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Jane",
            LastName = "Smith",
            UserName = "janesmith",
            Email = "jane.smith@example.com",
            Password = "SecurePassword456!",
            ConfirmPassword = "SecurePassword456!"
        };

        var expectedPasswordHash = "hashedSecurePassword456";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(expectedPasswordHash);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _passwordHasherMock.Verify(
            x => x.HashPassword(It.IsAny<User>(), command.Password),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidEmail_ShouldReturnFailure()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Invalid",
            LastName = "User",
            UserName = "invaliduser",
            Email = "not-an-email",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var passwordHash = "hashedPassword";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(passwordHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();

        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ab")]
    public async Task Handle_WithInvalidUserName_ShouldReturnFailure(string invalidUserName)
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Test",
            LastName = "User",
            UserName = invalidUserName,
            Email = "test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var passwordHash = "hashedPassword";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(passwordHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_WithInvalidFirstName_ShouldReturnFailure(string invalidFirstName)
    {
        // NOTE: Single-character names like "A" are intentionally allowed by the domain model
        // as some people have single-letter names. This test only validates empty/whitespace.

        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = invalidFirstName,
            LastName = "User",
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var passwordHash = "hashedPassword";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(passwordHash);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldGenerateEmailConfirmationToken()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Token",
            LastName = "Test",
            UserName = "tokentest",
            Email = "token.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var expectedToken = "generated-jwt-token";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns(expectedToken);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _jwtTokenServiceMock.Verify(
            x => x.GenerateEmailConfirmationToken(It.IsAny<User>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldSendConfirmationEmail()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Email",
            LastName = "Test",
            UserName = "emailtest",
            Email = "email.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var token = "confirmation-token";
        var frontendBaseUrl = "http://localhost:3000";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns(frontendBaseUrl);

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns(token);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _authEmailSenderMock.Verify(
            x => x.SendConfirmationLinkAsync(
                It.IsAny<User>(),
                command.Email,
                $"{frontendBaseUrl}/confirm-email?token={token}"),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldSaveChangesToDatabase()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Save",
            LastName = "Test",
            UserName = "savetest",
            Email = "save.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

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
    public async Task Handle_WithValidCommand_ShouldReturnUserId()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "UserId",
            LastName = "Test",
            UserName = "useridtest",
            Email = "userid.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        result.Value.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldAddUserToRepository()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Repository",
            LastName = "Test",
            UserName = "repotest",
            Email = "repo.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => capturedUser = user)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Once);

        capturedUser.Should().NotBeNull();
        capturedUser!.Email.Value.Should().Be(command.Email.ToLowerInvariant());
        capturedUser.UserName.Value.Should().Be(command.UserName);
        capturedUser.PasswordHash.Should().NotBeNullOrEmpty();
        capturedUser.EmailConfirmed.Should().BeFalse();
        capturedUser.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldStoreHashedPassword()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Password",
            LastName = "Test",
            UserName = "passwordtest",
            Email = "password.test@example.com",
            Password = "PlainTextPassword123!",
            ConfirmPassword = "PlainTextPassword123!"
        };

        var expectedHashedPassword = "hashed-PlainTextPassword123!";

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns(expectedHashedPassword);

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => capturedUser = user)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        capturedUser.Should().NotBeNull();
        capturedUser!.PasswordHash.Should().Be(expectedHashedPassword);
        capturedUser.PasswordHash.Should().NotBe(command.Password);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Cancellation",
            LastName = "Test",
            UserName = "canceltest",
            Email = "cancel.test@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        // Act
        var result = await _handler.Handle(command, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), cancellationToken),
            Times.Once);

        _unitOfWorkMock.Verify(
            x => x.SaveChangesAsync(cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldRaiseUserRegisteredDomainEvent()
    {
        // Arrange
        var command = new RegisterUserCommand
        {
            FirstName = "Domain",
            LastName = "Event",
            UserName = "domaineventuser",
            Email = "domainevent@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _passwordHasherMock
            .Setup(x => x.HashPassword(It.IsAny<User>(), command.Password))
            .Returns("hashedPassword");

        _configurationMock
            .Setup(x => x["Frontend:BaseUrl"])
            .Returns("http://localhost:3000");

        _jwtTokenServiceMock
            .Setup(x => x.GenerateEmailConfirmationToken(It.IsAny<User>()))
            .Returns("token");

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => capturedUser = user)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        capturedUser.Should().NotBeNull();

        var domainEvents = capturedUser!.GetDomainEvents();
        domainEvents.Should().ContainSingle(e => e is UserRegisteredDomainEvent);

        var registeredEvent = domainEvents.OfType<UserRegisteredDomainEvent>().Single();
        registeredEvent.UserId.Should().Be(capturedUser.Id);
        registeredEvent.Email.Should().Be(command.Email.ToLowerInvariant());
        registeredEvent.FirstName.Should().Be(command.FirstName);
        registeredEvent.LastName.Should().Be(command.LastName);
    }
}
