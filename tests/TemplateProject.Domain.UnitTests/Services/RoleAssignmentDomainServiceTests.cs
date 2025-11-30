using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Services;

/// <summary>
/// Comprehensive unit tests for RoleAssignmentDomainService.
/// Tests cover role assignment, revocation, hierarchy validation, and permission checks.
/// </summary>
public class RoleAssignmentDomainServiceTests
{
    private readonly RoleAssignmentDomainService _sut;

    public RoleAssignmentDomainServiceTests()
    {
        _sut = new RoleAssignmentDomainService();
    }

    #region CanAssignRole Tests

    [Fact]
    public void CanAssignRole_WhenRoleToAssignIsNull_ShouldReturnFailure()
    {
        // Arrange
        var assigningUser = CreateAdminUser();
        var targetUser = CreateRegularUser();

        // Act
        var result = _sut.CanAssignRole(null!, assigningUser, targetUser, new List<string>(), new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.RoleRequired");
    }

    [Fact]
    public void CanAssignRole_WhenAssigningUserIsNull_ShouldReturnFailure()
    {
        // Arrange
        var role = Role.Create("User", "Regular user role").Value;
        var targetUser = CreateRegularUser();

        // Act
        var result = _sut.CanAssignRole(role, null!, targetUser, new List<string>(), new List<string>());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.AssigningUserRequired");
    }

    [Fact]
    public void CanAssignRole_WhenTargetUserIsNull_ShouldReturnFailure()
    {
        // Arrange
        var role = Role.Create("User", "Regular user role").Value;
        var assigningUser = CreateAdminUser();

        // Act
        var result = _sut.CanAssignRole(role, assigningUser, null!, new List<string>(), new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.TargetUserRequired");
    }

    [Fact]
    public void CanAssignRole_WhenAssigningSystemRoleToSelf_ShouldReturnFailure()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role", isSystemRole: true).Value;
        var user = CreateRegularUser();

        // Act
        var result = _sut.CanAssignRole(adminRole, user, user, new List<string>(), new List<string>());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.CannotAssignSystemRoleToSelf");
    }

    [Fact]
    public void CanAssignRole_WhenTargetUserAlreadyHasRole_ShouldReturnFailure()
    {
        // Arrange
        var userRole = Role.Create("User", "Regular user role").Value;
        var assigningUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var targetUserCurrentRoles = new List<string> { "User" };

        // Act
        var result = _sut.CanAssignRole(userRole, assigningUser, targetUser, targetUserCurrentRoles, new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.RoleAlreadyAssigned");
    }

    [Fact]
    public void CanAssignRole_WhenAssigningSystemRoleWithoutPermissions_ShouldReturnFailure()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role", isSystemRole: true).Value;
        var assigningUser = CreateRegularUser(); // No admin permissions
        var targetUser = CreateRegularUser();
        var assigningUserRoles = new List<string> { "User" };

        // Act
        var result = _sut.CanAssignRole(adminRole, assigningUser, targetUser, new List<string>(), assigningUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.InsufficientPermissions");
    }

    [Fact]
    public void CanAssignRole_WhenAssigningHigherHierarchyRole_ShouldReturnFailure()
    {
        // Arrange - Admin trying to assign SuperAdmin role
        var superAdminRole = Role.Create("SuperAdmin", "Super Admin role").Value;
        var assigningUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var assigningUserRoles = new List<string> { "Admin" }; // Level 2

        // Act
        var result = _sut.CanAssignRole(superAdminRole, assigningUser, targetUser, new List<string>(), assigningUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.InsufficientHierarchyLevel");
    }

    [Fact]
    public void CanAssignRole_WhenAssigningSameOrLowerHierarchyRole_ShouldReturnSuccess()
    {
        // Arrange - Admin assigning User role
        var userRole = Role.Create("User", "Regular user role").Value;
        var assigningUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var assigningUserRoles = new List<string> { "Admin" }; // Level 2
        var targetUserCurrentRoles = new List<string>();

        // Act
        var result = _sut.CanAssignRole(userRole, assigningUser, targetUser, targetUserCurrentRoles, assigningUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void CanAssignRole_WhenSuperAdminAssignsAdminRole_ShouldReturnSuccess()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role").Value;
        var superAdminUser = CreateSuperAdminUser();
        var targetUser = CreateRegularUser();
        var assigningUserRoles = new List<string> { "SuperAdmin" }; // Level 1
        var targetUserCurrentRoles = new List<string>();

        // Act
        var result = _sut.CanAssignRole(adminRole, superAdminUser, targetUser, targetUserCurrentRoles, assigningUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void CanAssignRole_WhenAssigningNonHierarchyRole_ShouldReturnSuccess()
    {
        // Arrange - Custom role not in hierarchy
        var customRole = Role.Create("CustomRole", "Custom role").Value;
        var assigningUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var assigningUserRoles = new List<string> { "Admin" };
        var targetUserCurrentRoles = new List<string>();

        // Act
        var result = _sut.CanAssignRole(customRole, assigningUser, targetUser, targetUserCurrentRoles, assigningUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region ValidateRoleHierarchy Tests

    [Fact]
    public void ValidateRoleHierarchy_WhenRoleToAssignIsNull_ShouldReturnFailure()
    {
        // Act
        var result = _sut.ValidateRoleHierarchy(null!, new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.RoleRequired");
    }

    [Fact]
    public void ValidateRoleHierarchy_WhenAssigningUserRolesIsNull_ShouldReturnFailure()
    {
        // Arrange
        var role = Role.Create("User", "Regular user role").Value;

        // Act
        var result = _sut.ValidateRoleHierarchy(role, null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.AssigningUserRolesRequired");
    }

    [Fact]
    public void ValidateRoleHierarchy_WhenSystemRoleWithoutPermissions_ShouldReturnFailure()
    {
        // Arrange
        var systemRole = Role.Create("Admin", "Admin role", isSystemRole: true).Value;
        var assigningUserRoles = new List<string> { "User" }; // No system role

        // Act
        var result = _sut.ValidateRoleHierarchy(systemRole, assigningUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.InsufficientPermissions");
    }

    [Fact]
    public void ValidateRoleHierarchy_WhenSystemRoleWithPermissions_ShouldReturnSuccess()
    {
        // Arrange
        var systemRole = Role.Create("SystemUser", "System user role", isSystemRole: true).Value;
        var assigningUserRoles = new List<string> { "Admin" }; // Has system role

        // Act
        var result = _sut.ValidateRoleHierarchy(systemRole, assigningUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("Admin", "SuperAdmin")] // Level 2 trying to assign level 1
    [InlineData("Moderator", "Admin")] // Level 3 trying to assign level 2
    [InlineData("User", "Moderator")] // Level 4 trying to assign level 3
    public void ValidateRoleHierarchy_WhenTryingToAssignHigherLevel_ShouldReturnFailure(string assigningRole, string roleToAssign)
    {
        // Arrange
        var role = Role.Create(roleToAssign, $"{roleToAssign} role").Value;
        var assigningUserRoles = new List<string> { assigningRole };

        // Act
        var result = _sut.ValidateRoleHierarchy(role, assigningUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.InsufficientHierarchyLevel");
    }

    [Theory]
    [InlineData("SuperAdmin", "Admin")] // Level 1 assigning level 2
    [InlineData("Admin", "Moderator")] // Level 2 assigning level 3
    [InlineData("Moderator", "User")] // Level 3 assigning level 4
    [InlineData("User", "Guest")] // Level 4 assigning level 5
    public void ValidateRoleHierarchy_WhenAssigningLowerLevel_ShouldReturnSuccess(string assigningRole, string roleToAssign)
    {
        // Arrange
        var role = Role.Create(roleToAssign, $"{roleToAssign} role").Value;
        var assigningUserRoles = new List<string> { assigningRole };

        // Act
        var result = _sut.ValidateRoleHierarchy(role, assigningUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region CanRevokeRole Tests

    [Fact]
    public void CanRevokeRole_WhenRoleToRevokeIsNull_ShouldReturnFailure()
    {
        // Arrange
        var revokingUser = CreateAdminUser();
        var targetUser = CreateRegularUser();

        // Act
        var result = _sut.CanRevokeRole(null!, revokingUser, targetUser, new List<string>(), new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.RoleRequired");
    }

    [Fact]
    public void CanRevokeRole_WhenRevokingUserIsNull_ShouldReturnFailure()
    {
        // Arrange
        var role = Role.Create("User", "Regular user role").Value;
        var targetUser = CreateRegularUser();

        // Act
        var result = _sut.CanRevokeRole(role, null!, targetUser, new List<string> { "User" }, new List<string>());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.RevokingUserRequired");
    }

    [Fact]
    public void CanRevokeRole_WhenTargetUserIsNull_ShouldReturnFailure()
    {
        // Arrange
        var role = Role.Create("User", "Regular user role").Value;
        var revokingUser = CreateAdminUser();

        // Act
        var result = _sut.CanRevokeRole(role, revokingUser, null!, new List<string>(), new List<string> { "Admin" });

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.TargetUserRequired");
    }

    [Fact]
    public void CanRevokeRole_WhenRevokingSystemRoleWithoutPermissions_ShouldReturnFailure()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role", isSystemRole: true).Value;
        var revokingUser = CreateRegularUser();
        var targetUser = CreateAdminUser();
        var targetUserRoles = new List<string> { "Admin" };
        var revokingUserRoles = new List<string> { "User" }; // No system permissions

        // Act
        var result = _sut.CanRevokeRole(adminRole, revokingUser, targetUser, targetUserRoles, revokingUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.CannotRevokeSystemRole");
    }

    [Fact]
    public void CanRevokeRole_WhenRevokingSelfProtectedRole_ShouldReturnFailure()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role").Value;
        var user = CreateAdminUser();
        var targetUserRoles = new List<string> { "Admin" };
        var revokingUserRoles = new List<string> { "Admin" };

        // Act - User trying to revoke their own Admin role
        var result = _sut.CanRevokeRole(adminRole, user, user, targetUserRoles, revokingUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.CannotRevokeSelfRole");
    }

    [Fact]
    public void CanRevokeRole_WhenUserDoesNotHaveRole_ShouldReturnFailure()
    {
        // Arrange
        var moderatorRole = Role.Create("Moderator", "Moderator role").Value;
        var revokingUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var targetUserRoles = new List<string> { "User" }; // Doesn't have Moderator role
        var revokingUserRoles = new List<string> { "Admin" };

        // Act
        var result = _sut.CanRevokeRole(moderatorRole, revokingUser, targetUser, targetUserRoles, revokingUserRoles);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.RoleAssignment.RoleNotAssigned");
    }

    [Fact]
    public void CanRevokeRole_WhenValidRevocation_ShouldReturnSuccess()
    {
        // Arrange
        var moderatorRole = Role.Create("Moderator", "Moderator role").Value;
        var revokingUser = CreateAdminUser();
        var targetUser = CreateRegularUser();
        var targetUserRoles = new List<string> { "Moderator" }; // Has the role
        var revokingUserRoles = new List<string> { "Admin" };

        // Act
        var result = _sut.CanRevokeRole(moderatorRole, revokingUser, targetUser, targetUserRoles, revokingUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void CanRevokeRole_WhenSuperAdminRevokesAdminFromOtherUser_ShouldReturnSuccess()
    {
        // Arrange
        var adminRole = Role.Create("Admin", "Admin role", isSystemRole: true).Value;
        var superAdminUser = CreateSuperAdminUser();
        var targetUser = CreateAdminUser();
        var targetUserRoles = new List<string> { "Admin" };
        var revokingUserRoles = new List<string> { "SuperAdmin" }; // Has system permissions

        // Act
        var result = _sut.CanRevokeRole(adminRole, superAdminUser, targetUser, targetUserRoles, revokingUserRoles);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private User CreateRegularUser()
    {
        var user = User.Create("Regular", "User", "regularuser", "user@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();
        return user;
    }

    private User CreateAdminUser()
    {
        var user = User.Create("Admin", "User", "adminuser", "admin@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();

        // Assign Admin role
        var adminRole = Role.Create("Admin", "Administrator role", isSystemRole: true).Value;
        user.AssignRole(adminRole, Guid.NewGuid());

        return user;
    }

    private User CreateSuperAdminUser()
    {
        var user = User.Create("Super", "Admin", "superadmin", "superadmin@example.com", "HashedPassword123").Value;
        user.ConfirmEmail();

        // Assign SuperAdmin role
        var superAdminRole = Role.Create("SuperAdmin", "Super Administrator role", isSystemRole: true).Value;
        user.AssignRole(superAdminRole, Guid.NewGuid());

        return user;
    }

    #endregion
}
