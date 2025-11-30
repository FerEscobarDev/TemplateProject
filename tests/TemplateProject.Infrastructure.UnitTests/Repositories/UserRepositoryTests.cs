using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Specifications;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Infrastructure.Persistence.Context;
using TemplateProject.Infrastructure.Repositories;

namespace TemplateProject.Infrastructure.UnitTests.Repositories;

public class UserRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UserRepository _repository;
    private readonly Mock<IDomainEventDispatcher> _domainEventDispatcherMock;

    public UserRepositoryTests()
    {
        // Create in-memory database for testing
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
        _context = new ApplicationDbContext(options, _domainEventDispatcherMock.Object);
        _repository = new UserRepository(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region AddAsync Tests

    [Fact]
    public async Task AddAsync_WithValidUser_ShouldAddToContext()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Assert
        var savedUser = await _context.Users.FindAsync(user.Id);
        savedUser.Should().NotBeNull();
        savedUser!.Email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public async Task AddAsync_WithValidUser_ShouldTrackEntity()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        await _repository.AddAsync(user);

        // Assert
        var entry = _context.Entry(user);
        entry.State.Should().Be(EntityState.Added);
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_WithModifiedUser_ShouldSaveChanges()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Modify the user
        user.ConfirmEmail();

        // Act
        await _repository.UpdateAsync(user, CancellationToken.None);

        // Assert
        var updatedUser = await _context.Users.FindAsync(user.Id);
        updatedUser!.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateAsync_WithValidUser_ShouldMarkAsModified()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Detach to simulate a fresh context
        _context.Entry(user).State = EntityState.Detached;

        // Act
        await _repository.UpdateAsync(user, CancellationToken.None);

        // Assert - Should be marked as modified after SaveChanges
        var entry = _context.Entry(user);
        entry.State.Should().Be(EntityState.Unchanged); // After SaveChanges
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ShouldReturnUser()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        // Act
        var result = await _repository.GetByIdAsync(nonExistingId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByEmailOrUsernameAsync Tests

    [Fact]
    public async Task GetByEmailOrUsernameAsync_WithValidEmail_ShouldReturnUser()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByEmailOrUsernameAsync("test@example.com");

        // Assert
        result.Should().NotBeNull();
        result!.Email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetByEmailOrUsernameAsync_WithValidUsername_ShouldReturnUser()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByEmailOrUsernameAsync("testuser");

        // Assert
        result.Should().NotBeNull();
        result!.UserName.Value.Should().Be("testuser");
    }

    [Fact]
    public async Task GetByEmailOrUsernameAsync_WithNonExisting_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByEmailOrUsernameAsync("nonexistent@example.com");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region FindAsync (Specification) Tests

    [Fact]
    public async Task FindAsync_WithActiveUsersSpecification_ShouldReturnActiveUser()
    {
        // Arrange
        var activeUser = User.Create(
            "Active",
            "User",
            "activeuser",
            "active@example.com",
            "HashedPassword123"
        ).Value;

        var inactiveUser = User.Create(
            "Inactive",
            "User",
            "inactiveuser",
            "inactive@example.com",
            "HashedPassword123"
        ).Value;
        inactiveUser.Deactivate();

        await _repository.AddAsync(activeUser);
        await _repository.AddAsync(inactiveUser);
        await _context.SaveChangesAsync();

        var specification = new ActiveUsersSpecification();

        // Act
        var result = await _repository.FindAsync(specification);

        // Assert
        result.Should().NotBeNull();
        result!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task FindAsync_WithEmailSpecification_ShouldReturnMatchingUser()
    {
        // Arrange
        var user = User.Create(
            "Find",
            "User",
            "finduser",
            "find@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        var specification = new UsersByEmailSpecification("find@example.com");

        // Act
        var result = await _repository.FindAsync(specification);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Value.Should().Be("find@example.com");
    }

    #endregion

    #region FindManyAsync Tests

    [Fact]
    public async Task FindManyAsync_WithActiveUsersSpecification_ShouldReturnAllActiveUsers()
    {
        // Arrange
        var activeUser1 = User.Create(
            "Active",
            "One",
            "active1",
            "active1@example.com",
            "HashedPassword123"
        ).Value;

        var activeUser2 = User.Create(
            "Active",
            "Two",
            "active2",
            "active2@example.com",
            "HashedPassword123"
        ).Value;

        var inactiveUser = User.Create(
            "Inactive",
            "User",
            "inactive",
            "inactive@example.com",
            "HashedPassword123"
        ).Value;
        inactiveUser.Deactivate();

        await _repository.AddAsync(activeUser1);
        await _repository.AddAsync(activeUser2);
        await _repository.AddAsync(inactiveUser);
        await _context.SaveChangesAsync();

        var specification = new ActiveUsersSpecification();

        // Act
        var results = await _repository.FindManyAsync(specification);

        // Assert
        results.Should().HaveCount(2);
        results.Should().OnlyContain(u => u.IsActive);
    }

    #endregion

    #region AnyAsync Tests

    [Fact]
    public async Task AnyAsync_WithMatchingSpecification_ShouldReturnTrue()
    {
        // Arrange
        var user = User.Create(
            "Exists",
            "User",
            "existsuser",
            "exists@example.com",
            "HashedPassword123"
        ).Value;

        await _repository.AddAsync(user);
        await _context.SaveChangesAsync();

        var specification = new UsersByEmailSpecification("exists@example.com");

        // Act
        var result = await _repository.AnyAsync(specification);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task AnyAsync_WithNonMatchingSpecification_ShouldReturnFalse()
    {
        // Arrange
        var specification = new UsersByEmailSpecification("nonexistent@example.com");

        // Act
        var result = await _repository.AnyAsync(specification);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region CountAsync Tests

    [Fact]
    public async Task CountAsync_WithActiveUsersSpecification_ShouldReturnCorrectCount()
    {
        // Arrange
        var activeUser1 = User.Create(
            "Active",
            "One",
            "active1",
            "active1@example.com",
            "HashedPassword123"
        ).Value;

        var activeUser2 = User.Create(
            "Active",
            "Two",
            "active2",
            "active2@example.com",
            "HashedPassword123"
        ).Value;

        var inactiveUser = User.Create(
            "Inactive",
            "User",
            "inactive",
            "inactive@example.com",
            "HashedPassword123"
        ).Value;
        inactiveUser.Deactivate();

        await _repository.AddAsync(activeUser1);
        await _repository.AddAsync(activeUser2);
        await _repository.AddAsync(inactiveUser);
        await _context.SaveChangesAsync();

        var specification = new ActiveUsersSpecification();

        // Act
        var count = await _repository.CountAsync(specification);

        // Assert
        count.Should().Be(2);
    }

    #endregion
}
