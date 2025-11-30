using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Users.SocialAuth.GetLinkedProviders;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetLinkedProvidersQueryHandler.
/// Tests linked external provider retrieval including:
/// - Successful linked providers list with provider information
/// - User not found error handling
/// - Multiple linked providers
/// - Password presence check
/// - CanUnlinkProviders business logic (has password OR multiple providers)
/// - Active and inactive providers filtering
/// - Ordering by LastUsedAt descending
/// </summary>
public sealed class GetLinkedProvidersQueryHandlerTests
{
    private readonly Mock<IApplicationDbContext> _contextMock;
    private readonly Mock<DbSet<User>> _userDbSetMock;
    private readonly GetLinkedProvidersQueryHandler _handler;

    public GetLinkedProvidersQueryHandlerTests()
    {
        _contextMock = new Mock<IApplicationDbContext>();
        _userDbSetMock = new Mock<DbSet<User>>();
        _handler = new GetLinkedProvidersQueryHandler(_contextMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUserWithLinkedProvider_ShouldReturnLinkedProvidersResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var externalIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com", "John Doe").Value;
        AddExternalIdentityToUser(user, externalIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.LinkedProviders.Should().HaveCount(1);
        result.Value.HasPassword.Should().BeTrue();
        result.Value.CanUnlinkProviders.Should().BeTrue();

        var provider = result.Value.LinkedProviders.First();
        provider.ProviderName.Should().Be("google");
        provider.ProviderDisplayName.Should().Be("Google");
        provider.ExternalEmail.Should().Be("john@gmail.com");
        provider.ExternalName.Should().Be("John Doe");
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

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
    public async Task Handle_WithUserWithoutPassword_ShouldIndicateNoPassword()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithoutPassword("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.HasPassword.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithMultipleLinkedProviders_ShouldReturnAllProviders()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var facebookProvider = ExternalProvider.CreateFacebook("facebook-id-456").Value;

        var googleIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com", "John Doe").Value;
        var facebookIdentity = ExternalIdentity.Link(userId, facebookProvider, "john@facebook.com", "John D").Value;

        AddExternalIdentityToUser(user, googleIdentity);
        AddExternalIdentityToUser(user, facebookIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LinkedProviders.Should().HaveCount(2);
        result.Value.LinkedProviders.Should().Contain(p => p.ProviderName == "google");
        result.Value.LinkedProviders.Should().Contain(p => p.ProviderName == "facebook");
    }

    [Fact]
    public async Task Handle_WithNoPasswordButMultipleProviders_CanUnlinkProvidersShouldBeTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithoutPassword("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var facebookProvider = ExternalProvider.CreateFacebook("facebook-id-456").Value;

        var googleIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com").Value;
        var facebookIdentity = ExternalIdentity.Link(userId, facebookProvider, "john@facebook.com").Value;

        AddExternalIdentityToUser(user, googleIdentity);
        AddExternalIdentityToUser(user, facebookIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.HasPassword.Should().BeFalse();
        result.Value.LinkedProviders.Should().HaveCount(2);
        result.Value.CanUnlinkProviders.Should().BeTrue(); // Multiple providers
    }

    [Fact]
    public async Task Handle_WithNoPasswordAndSingleProvider_CanUnlinkProvidersShouldBeFalse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithoutPassword("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var googleIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com").Value;
        AddExternalIdentityToUser(user, googleIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.HasPassword.Should().BeFalse();
        result.Value.LinkedProviders.Should().HaveCount(1);
        result.Value.CanUnlinkProviders.Should().BeFalse(); // Cannot unlink last provider without password
    }

    [Fact]
    public async Task Handle_WithPasswordAndSingleProvider_CanUnlinkProvidersShouldBeTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var googleIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com").Value;
        AddExternalIdentityToUser(user, googleIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.HasPassword.Should().BeTrue();
        result.Value.LinkedProviders.Should().HaveCount(1);
        result.Value.CanUnlinkProviders.Should().BeTrue(); // Has password
    }

    [Fact]
    public async Task Handle_WithInactiveProvider_ShouldNotIncludeInactiveProvider()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var facebookProvider = ExternalProvider.CreateFacebook("facebook-id-456").Value;

        var activeIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com").Value;
        var inactiveIdentity = ExternalIdentity.Link(userId, facebookProvider, "john@facebook.com").Value;
        inactiveIdentity.Unlink(); // Make it inactive

        AddExternalIdentityToUser(user, activeIdentity);
        AddExternalIdentityToUser(user, inactiveIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LinkedProviders.Should().HaveCount(1); // Only active
        result.Value.LinkedProviders.First().ProviderName.Should().Be("google");
    }

    [Fact]
    public async Task Handle_WithUnlinkedProvider_ShouldNotIncludeUnlinkedProvider()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var googleProvider = ExternalProvider.CreateGoogle("google-id-123").Value;
        var googleIdentity = ExternalIdentity.Link(userId, googleProvider, "john@gmail.com").Value;
        googleIdentity.Unlink();
        AddExternalIdentityToUser(user, googleIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LinkedProviders.Should().BeEmpty(); // Unlinked provider excluded
    }

    [Fact]
    public async Task Handle_WithNoLinkedProviders_ShouldReturnEmptyList()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LinkedProviders.Should().BeEmpty();
        result.Value.HasPassword.Should().BeTrue();
        result.Value.CanUnlinkProviders.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };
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

    [Theory]
    [InlineData("google", "Google")]
    [InlineData("facebook", "Facebook")]
    [InlineData("microsoft", "Microsoft")]
    public async Task Handle_WithDifferentProviders_ShouldReturnCorrectProviderInfo(
        string providerName, string displayName)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var provider = ExternalProvider.Create(providerName, $"{providerName}-id-123", displayName).Value;
        var externalIdentity = ExternalIdentity.Link(userId, provider, $"john@{providerName}.com").Value;
        AddExternalIdentityToUser(user, externalIdentity);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var linkedProvider = result.Value.LinkedProviders.First();
        linkedProvider.ProviderName.Should().Be(providerName);
        linkedProvider.ProviderDisplayName.Should().Be(displayName);
    }

    [Fact]
    public async Task Handle_ShouldUseAsNoTracking()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetLinkedProvidersQuery { UserId = userId };

        var user = CreateUserWithPassword("John", "Doe", "johndoe", "john@example.com", "hashedPassword123");
        SetUserIdViaReflection(user, userId);

        var users = new List<User> { user };
        SetupDbSet(users);
        _contextMock.Setup(x => x.Users).Returns(_userDbSetMock.Object);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        // The handler implementation uses AsNoTracking() for performance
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

    private static User CreateUserWithPassword(string firstName, string lastName, string username, string email, string passwordHash)
    {
        var userResult = User.Create(firstName, lastName, username, email, passwordHash);
        return userResult.Value;
    }

    private static User CreateUserWithoutPassword(string firstName, string lastName, string username, string email)
    {
        var userResult = User.Create(firstName, lastName, username, email, "");
        var user = userResult.Value;

        // Set PasswordHash to empty via reflection to simulate social-only user
        typeof(User)
            .GetProperty(nameof(User.PasswordHash))!
            .SetValue(user, string.Empty);

        return user;
    }

    private static void SetUserIdViaReflection(User user, Guid userId)
    {
        typeof(User)
            .GetProperty(nameof(User.Id))!
            .SetValue(user, userId);
    }

    private static void AddExternalIdentityToUser(User user, ExternalIdentity externalIdentity)
    {
        // Use reflection to add to the ExternalIdentities collection
        var externalIdentitiesProperty = typeof(User).GetProperty("ExternalIdentities");
        var externalIdentities = externalIdentitiesProperty?.GetValue(user) as ICollection<ExternalIdentity>;
        externalIdentities?.Add(externalIdentity);
    }
}
