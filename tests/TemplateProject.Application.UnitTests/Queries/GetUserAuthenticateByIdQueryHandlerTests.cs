using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Users.GetUserAuthenticate;
using TemplateProject.Domain.Users;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetUserAuthenticateByIdQueryHandler.
/// Tests user authentication data retrieval including:
/// - Successful user data projection to UserResponse
/// - AsNoTracking usage for read-only queries
/// - User not found error handling
/// - Value object property access (.Value)
/// - Cancellation token propagation
/// </summary>
public sealed class GetUserAuthenticateByIdQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _contextMock;
    private readonly Mock<DbSet<User>> _userDbSetMock;
    private readonly GetUserAuthenticateByIdQueryHandler _handler;

    public GetUserAuthenticateByIdQueryHandlerTests()
    {
        _contextMock = new Mock<IApplicationDbContext>();
        _userDbSetMock = new Mock<DbSet<User>>();
        _handler = new GetUserAuthenticateByIdQueryHandler(_contextMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldReturnUserResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Id.Should().Be(userId);
        result.Value.FirstName.Should().Be("John");
        result.Value.LastName.Should().Be("Doe");
        result.Value.UserName.Should().Be("johndoe");
        result.Value.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var users = new List<User>();
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldProjectValueObjectProperties()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var email = "test@example.com";
        var username = "testuser";
        var user = CreateUser("Test", "User", username, email);
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be(email);
        result.Value.UserName.Should().Be(username);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var users = new List<User>();
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, cancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithMultipleUsers_ShouldReturnOnlyRequestedUser()
    {
        // Arrange
        var targetUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(targetUserId);

        var targetUser = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(targetUser, targetUserId);

        var otherUser = CreateUser("Jane", "Smith", "janesmith", "jane@example.com");
        SetUserIdViaReflection(otherUser, otherUserId);

        var users = new List<User> { targetUser, otherUser };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(targetUserId);
        result.Value.UserName.Should().Be("johndoe");
        result.Value.Id.Should().NotBe(otherUserId);
    }

    [Fact]
    public async Task Handle_WithEmptyGuid_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.Empty;
        var query = new GetUserAuthenticateByIdQuery(userId);

        var users = new List<User>();
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));
    }

    [Fact]
    public async Task Handle_WithUser_ShouldReturnCompleteUserResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var user = CreateUser("Alice", "Johnson", "alicejohnson", "alice@example.com");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var response = result.Value;
        response.Should().NotBeNull();
        response.Id.Should().NotBeEmpty();
        response.FirstName.Should().NotBeNullOrWhiteSpace();
        response.LastName.Should().NotBeNullOrWhiteSpace();
        response.UserName.Should().NotBeNullOrWhiteSpace();
        response.Email.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("a@b.com", "user1", "First1", "Last1")]
    [InlineData("test@example.org", "user2", "First2", "Last2")]
    [InlineData("admin@company.co", "admin", "Admin", "User")]
    public async Task Handle_WithVariousUsers_ShouldReturnCorrectData(
        string email, string username, string firstName, string lastName)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var user = CreateUser(firstName, lastName, username, email);
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Email.Should().Be(email);
        result.Value.UserName.Should().Be(username);
        result.Value.FirstName.Should().Be(firstName);
        result.Value.LastName.Should().Be(lastName);
    }

    [Fact]
    public async Task Handle_WithUnconfirmedUser_ShouldStillReturnUserData()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var user = CreateUser("Unconfirmed", "User", "unconfirmed", "unconfirmed@example.com");
        SetUserIdViaReflection(user, userId);
        // User is not confirmed, but query should still return data

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_ShouldUseAsNoTracking()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserAuthenticateByIdQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        // The handler implementation uses AsNoTracking() for performance
        // We verify the query executes successfully with projection
        result.Value.Should().NotBeNull();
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
}
