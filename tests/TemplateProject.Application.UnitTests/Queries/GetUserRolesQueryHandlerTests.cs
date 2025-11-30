using FluentAssertions;
using Moq;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Users.Roles.Queries;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.UnitTests.Queries;

/// <summary>
/// Unit tests for GetUserRolesQueryHandler.
/// Tests user roles retrieval including:
/// - Successful role data with assigned/revoked by information
/// - User not found error handling
/// - Multiple user roles retrieval
/// - Active and revoked roles handling
/// - Empty roles list handling
/// - Assigned by and revoked by user information lookup
/// </summary>
public sealed class GetUserRolesQueryHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IUserRoleRepository> _userRoleRepositoryMock;
    private readonly GetUserRolesQueryHandler _handler;

    public GetUserRolesQueryHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _userRoleRepositoryMock = new Mock<IUserRoleRepository>();
        _handler = new GetUserRolesQueryHandler(
            _userRepositoryMock.Object,
            _userRoleRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WithExistingUser_ShouldReturnUserRolesResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var role = Role.Create("Admin", "Administrator role").Value;
        var userRole = UserRole.Assign(userId, role, assignedByUserId).Value;
        var userRoles = new List<UserRole> { userRole };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.UserEmail.Should().Be("john@example.com");
        result.Value.UserFullName.Should().Be("John Doe");
        result.Value.Roles.Should().HaveCount(1);

        var roleDto = result.Value.Roles.First();
        roleDto.RoleName.Should().Be("Admin");
        roleDto.RoleDescription.Should().Be("Administrator role");
        roleDto.IsActive.Should().BeTrue();
        roleDto.AssignedByName.Should().Be("Admin User");
    }

    [Fact]
    public async Task Handle_WithNonExistentUser_ShouldReturnNotFoundError()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.NotFound(userId));

        _userRoleRepositoryMock.Verify(
            x => x.GetByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithMultipleRoles_ShouldReturnAllRoles()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var adminRole = Role.Create("Admin", "Administrator role").Value;
        var moderatorRole = Role.Create("Moderator", "Moderator role").Value;

        var userRole1 = UserRole.Assign(userId, adminRole, assignedByUserId).Value;
        var userRole2 = UserRole.Assign(userId, moderatorRole, assignedByUserId).Value;
        var userRoles = new List<UserRole> { userRole1, userRole2 };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Roles.Should().HaveCount(2);
        result.Value.Roles.Should().Contain(r => r.RoleName == "Admin");
        result.Value.Roles.Should().Contain(r => r.RoleName == "Moderator");
    }

    [Fact]
    public async Task Handle_WithRevokedRole_ShouldIncludeRevokedInformation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var revokedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var revokedByUser = CreateUser("Super", "Admin", "superadmin", "superadmin@example.com");
        SetUserIdViaReflection(revokedByUser, revokedByUserId);

        var role = Role.Create("Moderator", "Moderator role").Value;
        var userRole = UserRole.Assign(userId, role, assignedByUserId).Value;
        userRole.Revoke(revokedByUserId);
        var userRoles = new List<UserRole> { userRole };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignedByUser);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(revokedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var roleDto = result.Value.Roles.First();
        roleDto.IsActive.Should().BeFalse();
        roleDto.RevokedAt.Should().NotBeNull();
        roleDto.RevokedByName.Should().Be("Super Admin");
    }

    [Fact]
    public async Task Handle_WithNoRoles_ShouldReturnEmptyRolesList()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var userRoles = new List<UserRole>();

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Roles.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithSystemRole_ShouldIndicateSystemRole()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("System", "Admin", "system", "system@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var systemRole = Role.CreateSystemRole("SuperAdmin", "System administrator role").Value;
        var userRole = UserRole.Assign(userId, systemRole, assignedByUserId).Value;
        var userRoles = new List<UserRole> { userRole };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var roleDto = result.Value.Roles.First();
        roleDto.IsSystemRole.Should().BeTrue();
        roleDto.RoleName.Should().Be("SuperAdmin");
    }

    [Fact]
    public async Task Handle_WithUnknownAssignedByUser_ShouldReturnUnknownUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var role = Role.Create("Admin", "Administrator role").Value;
        var userRole = UserRole.Assign(userId, role, assignedByUserId).Value;
        var userRoles = new List<UserRole> { userRole };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var roleDto = result.Value.Roles.First();
        roleDto.AssignedByName.Should().Be("Unknown User");
    }

    [Fact]
    public async Task Handle_WhenCancellationRequested_ShouldPassCancellationToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);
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
    public async Task Handle_WithMixedActiveAndRevokedRoles_ShouldReturnAllRoles()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var assignedByUserId = Guid.NewGuid();
        var revokedByUserId = Guid.NewGuid();
        var query = new GetUserRolesQuery(userId);

        var user = CreateUser("John", "Doe", "johndoe", "john@example.com");
        SetUserIdViaReflection(user, userId);

        var assignedByUser = CreateUser("Admin", "User", "admin", "admin@example.com");
        SetUserIdViaReflection(assignedByUser, assignedByUserId);

        var revokedByUser = CreateUser("Super", "Admin", "superadmin", "superadmin@example.com");
        SetUserIdViaReflection(revokedByUser, revokedByUserId);

        var activeRole = Role.Create("Admin", "Administrator role").Value;
        var revokedRole = Role.Create("Moderator", "Moderator role").Value;

        var activeUserRole = UserRole.Assign(userId, activeRole, assignedByUserId).Value;
        var revokedUserRole = UserRole.Assign(userId, revokedRole, assignedByUserId).Value;
        revokedUserRole.Revoke(revokedByUserId);

        var userRoles = new List<UserRole> { activeUserRole, revokedUserRole };

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(assignedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignedByUser);

        _userRepositoryMock
            .Setup(x => x.GetByIdAsync(revokedByUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedByUser);

        _userRoleRepositoryMock
            .Setup(x => x.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userRoles);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Roles.Should().HaveCount(2);
        result.Value.Roles.Should().Contain(r => r.RoleName == "Admin" && r.IsActive);
        result.Value.Roles.Should().Contain(r => r.RoleName == "Moderator" && !r.IsActive);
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
