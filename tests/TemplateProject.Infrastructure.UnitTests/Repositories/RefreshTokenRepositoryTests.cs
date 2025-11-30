using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Infrastructure.Persistence.Context;
using TemplateProject.Infrastructure.Repositories;
using DeviceInfo = TemplateProject.Domain.Users.ValueObjects.DeviceInfo;
using SessionMetadata = TemplateProject.Domain.Users.ValueObjects.SessionMetadata;

namespace TemplateProject.Infrastructure.UnitTests.Repositories;

public class RefreshTokenRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly RefreshTokensRepository _repository;
    private readonly User _testUser;
    private readonly Mock<IDomainEventDispatcher> _domainEventDispatcherMock;

    public RefreshTokenRepositoryTests()
    {
        // Create in-memory database for testing
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
        _context = new ApplicationDbContext(options, _domainEventDispatcherMock.Object);
        _repository = new RefreshTokensRepository(_context);

        // Create a test user
        _testUser = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        _context.Users.Add(_testUser);
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region AddAsync Tests

    [Fact]
    public async Task AddAsync_WithValidToken_ShouldAddToContext()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "test-token-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        // Act
        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Assert
        var savedToken = await _context.RefreshTokens.FindAsync(token.Id);
        savedToken.Should().NotBeNull();
        savedToken!.TokenHash.Should().Be("test-token-hash");
    }

    [Fact]
    public async Task AddAsync_WithValidToken_ShouldTrackEntity()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "test-token-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        // Act
        await _repository.AddAsync(token);

        // Assert
        var entry = _context.Entry(token);
        entry.State.Should().Be(EntityState.Added);
    }

    #endregion

    #region Update Tests

    [Fact]
    public void Update_WithModifiedToken_ShouldMarkAsModified()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "test-token-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        _context.RefreshTokens.Add(token);
        _context.SaveChanges();

        // Modify the token
        token.Revoke();

        // Act
        _repository.Update(token);

        // Assert
        var entry = _context.Entry(token);
        entry.State.Should().Be(EntityState.Modified);
    }

    #endregion

    #region GetValidTokenWithUserAsync Tests

    [Fact]
    public async Task GetValidTokenWithUserAsync_WithValidToken_ShouldReturnTokenWithUser()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "valid-token-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Clear the context to ensure fresh load
        _context.ChangeTracker.Clear();

        // Act
        var result = await _repository.GetValidTokenWithUserAsync("valid-token-hash");

        // Assert
        result.Should().NotBeNull();
        result!.TokenHash.Should().Be("valid-token-hash");
        result.User.Should().NotBeNull();
        result.User.Email.Value.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetValidTokenWithUserAsync_WithRevokedToken_ShouldReturnNull()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "revoked-token-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );
        token.Revoke();

        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetValidTokenWithUserAsync("revoked-token-hash");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetValidTokenWithUserAsync_WithNonExistingToken_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetValidTokenWithUserAsync("non-existing-hash");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetValidByHashAsync Tests

    [Fact]
    public async Task GetValidByHashAsync_WithValidToken_ShouldReturnToken()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "valid-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetValidByHashAsync("valid-hash");

        // Assert
        result.Should().NotBeNull();
        result!.TokenHash.Should().Be("valid-hash");
        result.Revoked.Should().BeFalse();
    }

    [Fact]
    public async Task GetValidByHashAsync_WithRevokedToken_ShouldReturnNull()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "revoked-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );
        token.Revoke();

        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetValidByHashAsync("revoked-hash");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ShouldReturnToken()
    {
        // Arrange
        var token = RefreshToken.CreateForTesting(
            "test-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(token);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(token.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(token.Id);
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

    #region GetRefreshTokensByUserIdAsync Tests

    [Fact]
    public async Task GetRefreshTokensByUserIdAsync_WithMultipleTokens_ShouldReturnAllTokens()
    {
        // Arrange
        var token1 = RefreshToken.CreateForTesting(
            "hash1",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        var token2 = RefreshToken.CreateForTesting(
            "hash2",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(token1);
        await _repository.AddAsync(token2);
        await _context.SaveChangesAsync();

        // Act
        var results = await _repository.GetRefreshTokensByUserIdAsync(_testUser.Id);

        // Assert
        results.Should().HaveCount(2);
        results.Should().Contain(t => t.TokenHash == "hash1");
        results.Should().Contain(t => t.TokenHash == "hash2");
    }

    #endregion

    #region GetByUserIdAsync Tests

    [Fact]
    public async Task GetByUserIdAsync_WithMultipleTokens_ShouldReturnOrderedByCreatedAt()
    {
        // Arrange
        var olderToken = RefreshToken.CreateForTesting(
            "older-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        // Wait a bit to ensure different CreatedAt times
        await Task.Delay(10);

        var newerToken = RefreshToken.CreateForTesting(
            "newer-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(olderToken);
        await _repository.AddAsync(newerToken);
        await _context.SaveChangesAsync();

        // Act
        var results = await _repository.GetByUserIdAsync(_testUser.Id);

        // Assert
        results.Should().HaveCount(2);
        results.First().TokenHash.Should().Be("newer-hash"); // Newer token should be first
    }

    #endregion

    #region GetActiveByUserIdAsync Tests

    [Fact]
    public async Task GetActiveByUserIdAsync_WithMixedTokens_ShouldReturnOnlyActive()
    {
        // Arrange
        var activeToken = RefreshToken.CreateForTesting(
            "active-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        var revokedToken = RefreshToken.CreateForTesting(
            "revoked-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );
        revokedToken.Revoke();

        var expiredToken = RefreshToken.CreateForTesting(
            "expired-hash",
            DateTime.UtcNow.AddDays(-1), // Expired yesterday
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );

        await _repository.AddAsync(activeToken);
        await _repository.AddAsync(revokedToken);
        await _repository.AddAsync(expiredToken);
        await _context.SaveChangesAsync();

        // Act
        var results = await _repository.GetActiveByUserIdAsync(_testUser.Id);

        // Assert
        results.Should().HaveCount(1);
        results.First().TokenHash.Should().Be("active-hash");
        results.First().Revoked.Should().BeFalse();
        results.First().ExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task GetActiveByUserIdAsync_WithNoActiveTokens_ShouldReturnEmptyList()
    {
        // Arrange
        var revokedToken = RefreshToken.CreateForTesting(
            "revoked-hash",
            DateTime.UtcNow.AddDays(7),
            _testUser,
            DeviceInfo.CreateUnknown(),
            SessionMetadata.CreateNew("127.0.0.1")
        );
        revokedToken.Revoke();

        await _repository.AddAsync(revokedToken);
        await _context.SaveChangesAsync();

        // Act
        var results = await _repository.GetActiveByUserIdAsync(_testUser.Id);

        // Assert
        results.Should().BeEmpty();
    }

    #endregion
}
