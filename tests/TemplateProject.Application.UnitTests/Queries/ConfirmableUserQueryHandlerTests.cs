using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for ConfirmableUserQueryHandler.
/// Tests user confirmability check by email or username including:
/// - User found with confirmed email
/// - User found with unconfirmed email
/// - User not found scenarios
/// - Case-insensitive email matching
/// - Case-sensitive username matching
/// - Empty and whitespace input handling
/// </summary>
public sealed class ConfirmableUserQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _contextMock;
    private readonly Mock<DbSet<User>> _userDbSetMock;
    private readonly ConfirmableUserQueryHandler _handler;

    public ConfirmableUserQueryHandlerTests()
    {
        _contextMock = new Mock<IApplicationDbContext>();
        _userDbSetMock = new Mock<DbSet<User>>();
        _handler = new ConfirmableUserQueryHandler(_contextMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUserByEmail_ShouldReturnUserExistsWithConfirmationStatus()
    {
        // Arrange
        var email = "test@example.com";
        var query = new ConfirmableUserQuery(email);

        var user = CreateConfirmedUser("John", "Doe", "johndoe", email);
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
        result.Value.IsConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithExistingUserByUsername_ShouldReturnUserExistsWithConfirmationStatus()
    {
        // Arrange
        var username = "johndoe";
        var query = new ConfirmableUserQuery(username);

        var user = CreateConfirmedUser("John", "Doe", username, "john@example.com");
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
        result.Value.IsConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithUnconfirmedUser_ShouldReturnUserExistsButNotConfirmed()
    {
        // Arrange
        var email = "unconfirmed@example.com";
        var query = new ConfirmableUserQuery(email);

        var user = CreateUnconfirmedUser("Jane", "Smith", "janesmith", email);
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
        result.Value.IsConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnUserDoesNotExist()
    {
        // Arrange
        var email = "nonexistent@example.com";
        var query = new ConfirmableUserQuery(email);

        var users = new List<User>();

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeFalse();
        result.Value.IsConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithEmailInDifferentCase_ShouldMatchUserCaseInsensitively()
    {
        // Arrange
        var email = "TEST@EXAMPLE.COM";
        var query = new ConfirmableUserQuery(email);

        var user = CreateConfirmedUser("John", "Doe", "johndoe", "test@example.com");
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
        result.Value.IsConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithUsernameCaseSensitive_ShouldMatchExactly()
    {
        // Arrange
        var username = "JohnDoe";
        var query = new ConfirmableUserQuery(username);

        var user = CreateConfirmedUser("John", "Doe", "JohnDoe", "john@example.com");
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithWhitespaceInput_ShouldReturnUserDoesNotExist()
    {
        // Arrange
        var query = new ConfirmableUserQuery("   ");

        var users = new List<User>();

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Exist.Should().BeFalse();
        result.Value.IsConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var query = new ConfirmableUserQuery("test@example.com");
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var users = new List<User>();
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, cancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithMultipleUsers_ShouldReturnFirstMatch()
    {
        // Arrange
        var email = "shared@example.com";
        var query = new ConfirmableUserQuery(email);

        var user1 = CreateConfirmedUser("John", "Doe", "johndoe", email);
        var user2 = CreateUnconfirmedUser("Jane", "Smith", "janesmith", email);
        var users = new List<User> { user1, user2 };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Exist.Should().BeTrue();
        // Should return the first match (user1 is confirmed)
        result.Value.IsConfirmed.Should().BeTrue();
    }

    [Theory]
    [InlineData("test@example.com")]
    [InlineData("TEST@EXAMPLE.COM")]
    [InlineData("Test@Example.Com")]
    public async Task Handle_WithVariousEmailCases_ShouldMatchCaseInsensitively(string emailInput)
    {
        // Arrange
        var query = new ConfirmableUserQuery(emailInput);

        var user = CreateConfirmedUser("John", "Doe", "johndoe", "test@example.com");
        var users = new List<User> { user };

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Exist.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithEmptyUserList_ShouldReturnUserDoesNotExist()
    {
        // Arrange
        var query = new ConfirmableUserQuery("test@example.com");
        var users = new List<User>();

        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Exist.Should().BeFalse();
        result.Value.IsConfirmed.Should().BeFalse();
    }

    // Helper methods

    private void SetupDbSet(List<User> users)
    {
        var queryable = users.AsQueryable();

        _userDbSetMock.As<IQueryable<User>>()
            .Setup(m => m.Provider)
            .Returns(queryable.Provider);

        _userDbSetMock.As<IQueryable<User>>()
            .Setup(m => m.Expression)
            .Returns(queryable.Expression);

        _userDbSetMock.As<IQueryable<User>>()
            .Setup(m => m.ElementType)
            .Returns(queryable.ElementType);

        _userDbSetMock.As<IQueryable<User>>()
            .Setup(m => m.GetEnumerator())
            .Returns(() => queryable.GetEnumerator());
    }

    private static User CreateConfirmedUser(string firstName, string lastName, string username, string email)
    {
        var userResult = User.Create(firstName, lastName, username, email, "hashedPassword123");
        var user = userResult.Value;
        user.ConfirmEmail();
        return user;
    }

    private static User CreateUnconfirmedUser(string firstName, string lastName, string username, string email)
    {
        var userResult = User.Create(firstName, lastName, username, email, "hashedPassword123");
        return userResult.Value;
    }
}
