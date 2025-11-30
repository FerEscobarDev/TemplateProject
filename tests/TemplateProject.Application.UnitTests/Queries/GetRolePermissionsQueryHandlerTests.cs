using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Roles.Queries;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetRolePermissionsQueryHandler.
/// Tests comprehensive role and permission retrieval including:
/// - Active user roles and permissions
/// - Permission grant/revoke tracking with user information
/// - Effective permissions calculation (direct + role-based)
/// - Multiple permission handling
/// - User not found error handling
/// - Unknown granted/revoked by user handling
/// </summary>
public sealed class GetRolePermissionsQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IUserRoleRepository> _userRoleRepositoryMock;
    private readonly Mock<IUserPermissionRepository> _userPermissionRepositoryMock;
    private readonly GetRolePermissionsQueryHandler _handler;

    public GetRolePermissionsQueryHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _userRoleRepositoryMock = new Mock<IUserRoleRepository>();
        _userPermissionRepositoryMock = new Mock<IUserPermissionRepository>();
        _handler = new GetRolePermissionsQueryHandler(
            _userRepositoryMock.Object,
            _userRoleRepositoryMock.Object,
            _userPermissionRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldReturnRolePermissionsResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var permission = Permission.Create("read", "users", "Read user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.UserEmail.Should().Be("john@example.com");
        result.Value.UserFullName.Should().Be("John Doe");
        result.Value.DirectPermissions.Should().HaveCount(1);

        var permDto = result.Value.DirectPermissions.First();
        permDto.PermissionName.Should().Be("read");
        permDto.PermissionCategory.Should().Be("users");
        permDto.GrantedByName.Should().Be("Admin User");
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));

        _userRoleRepositoryMock.Verify(
            x => x.GetActiveByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _userPermissionRepositoryMock.Verify(
            x => x.GetByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithActiveRoles_ShouldIncludeRoleNames()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var adminRole = Role.Create("Admin", "Administrator role").Value;
        var userRole = UserRole.Assign(userId, adminRole, assignedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole> { userRole });

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission>());

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ActiveRoles.Should().Contain("Admin");
        result.Value.AllEffectivePermissions.Should().Contain("role.Admin");
    }

    [Fact]
    public async Task Handle_WithMultiplePermissions_ShouldReturnAllPermissions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var readPermission = Permission.Create("read", "users", "Read user data").Value;
        var writePermission = Permission.Create("write", "users", "Write user data").Value;

        var userPerm1 = UserPermission.Grant(userId, readPermission, grantedByUserId).Value;
        var userPerm2 = UserPermission.Grant(userId, writePermission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPerm1, userPerm2 });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.DirectPermissions.Should().HaveCount(2);
        result.Value.DirectPermissions.Should().Contain(p => p.PermissionName == "read");
        result.Value.DirectPermissions.Should().Contain(p => p.PermissionName == "write");
    }

    [Fact]
    public async Task Handle_WithRevokedPermission_ShouldIncludeRevokedInformation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var revokedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var revokedByUser = CreateUser("Super", "Admin", "superadmin", "superadmin@example.com");
        SetUserIdViaReflection(revokedByUser, revokedByUserId);

        var permission = Permission.Create("delete", "users", "Delete user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;
        userPermission.Revoke(revokedByUserId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(revokedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var permDto = result.Value.DirectPermissions.First();
        permDto.IsActive.Should().BeFalse();
        permDto.RevokedAt.Should().NotBeNull();
        permDto.RevokedByName.Should().Be("Super Admin");
    }

    [Fact]
    public async Task Handle_WithActivePermissions_ShouldIncludeInEffectivePermissions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var permission = Permission.Create("read", "users", "Read user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AllEffectivePermissions.Should().Contain("users.read");
    }

    [Fact]
    public async Task Handle_WithNoPermissionsOrRoles_ShouldReturnEmptyLists()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission>());

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ActiveRoles.Should().BeEmpty();
        result.Value.DirectPermissions.Should().BeEmpty();
        result.Value.AllEffectivePermissions.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithUnknownGrantedByUser_ShouldReturnUnknownUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var permission = Permission.Create("read", "users", "Read user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var permDto = result.Value.DirectPermissions.First();
        permDto.GrantedByName.Should().Be("Unknown User");
    }

    [Fact]
    public async Task Handle_WithRolesAndPermissions_ShouldCombineEffectivePermissions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var assignedByUser = CreateUser("Super", "Admin", "superadmin", "superadmin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var adminRole = Role.Create("Admin", "Administrator role").Value;
        var userRole = UserRole.Assign(userId, adminRole, assignedByUserId).Value;

        var permission = Permission.Create("read", "users", "Read user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole> { userRole });

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AllEffectivePermissions.Should().Contain("users.read");
        result.Value.AllEffectivePermissions.Should().Contain("role.Admin");
        result.Value.AllEffectivePermissions.Should().HaveCountGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);
        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        await _handler.Handle(query, cancellationToken);

        // Assert
        _userRepositoryMock.Verify(
            x => x.GetByIdAsync(userId, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithPermissionFullName_ShouldUseCategoryDotName()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var grantedByUserId = Guid.NewGuid();
        var query = new GetRolePermissionsQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var grantedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(grantedByUser, grantedByUserId);

        var permission = Permission.Create("read", "users", "Read user data").Value;
        var userPermission = UserPermission.Grant(userId, permission, grantedByUserId).Value;

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(grantedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grantedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetActiveByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserRole>());

        _userPermissionRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UserPermission> { userPermission });

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var permDto = result.Value.DirectPermissions.First();
        permDto.FullPermissionName.Should().Be("users.read");
    }

    // Helper methods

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
