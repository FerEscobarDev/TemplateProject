using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity role management functionality.
/// </summary>
public class UserRoleManagementTests
{
    private User CreateValidUser()
    {
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
        user.ConfirmEmail();
        user.ClearDomainEvents();
        return user;
    }

    private Role CreateValidRole(string name = "Admin", bool isSystemRole = false)
    {
        return Role.Create(name, $"{name} role", isSystemRole).Value;
    }

    #region AssignRole Tests

    [Fact]
    public void AssignRole_WithValidRole_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        var assignedBy = Guid.NewGuid();

        // Act
        var result = user.AssignRole(role, assignedBy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.UserRoles.Should().HaveCount(1);
    }

    [Fact]
    public void AssignRole_WithNullRole_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var assignedBy = Guid.NewGuid();

        // Act
        var result = user.AssignRole(null!, assignedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.RoleRequired");
    }

    [Fact]
    public void AssignRole_WithEmptyAssignedBy_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();

        // Act
        var result = user.AssignRole(role, Guid.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.InvalidAssignedBy");
    }

    [Fact]
    public void AssignRole_ToInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        var role = CreateValidRole();
        var assignedBy = Guid.NewGuid();

        // Act
        var result = user.AssignRole(role, assignedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Role.InactiveUser");
    }

    [Fact]
    public void AssignRole_DuplicateRole_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        var assignedBy = Guid.NewGuid();
        user.AssignRole(role, assignedBy);

        // Act
        var result = user.AssignRole(role, assignedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Role.AlreadyAssigned");
    }

    [Fact]
    public void AssignRole_MultipleRoles_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var adminRole = CreateValidRole("Admin");
        var moderatorRole = CreateValidRole("Moderator");
        var assignedBy = Guid.NewGuid();

        // Act
        user.AssignRole(adminRole, assignedBy);
        user.AssignRole(moderatorRole, assignedBy);

        // Assert
        user.UserRoles.Should().HaveCount(2);
        user.HasRole(adminRole).Should().BeTrue();
        user.HasRole(moderatorRole).Should().BeTrue();
    }

    #endregion

    #region HasRole Tests

    [Fact]
    public void HasRole_WithAssignedRole_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());

        // Act & Assert
        user.HasRole(role).Should().BeTrue();
    }

    [Fact]
    public void HasRole_WithUnassignedRole_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var assignedRole = CreateValidRole("Admin");
        var unassignedRole = CreateValidRole("Moderator");
        user.AssignRole(assignedRole, Guid.NewGuid());

        // Act & Assert
        user.HasRole(unassignedRole).Should().BeFalse();
    }

    [Fact]
    public void HasRole_WithNullRole_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasRole(null!).Should().BeFalse();
    }

    [Fact]
    public void HasRole_WithRevokedRole_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());
        user.RevokeRole(role, Guid.NewGuid());

        // Act & Assert
        user.HasRole(role).Should().BeFalse();
    }

    [Fact]
    public void HasRole_IsCaseInsensitive()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole("Admin");
        user.AssignRole(role, Guid.NewGuid());
        var roleWithDifferentCase = CreateValidRole("ADMIN");

        // Act & Assert
        user.HasRole(roleWithDifferentCase).Should().BeTrue();
    }

    #endregion

    #region RevokeRole Tests

    [Fact]
    public void RevokeRole_WithAssignedRole_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokeRole(role, revokedBy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.HasRole(role).Should().BeFalse();
    }

    [Fact]
    public void RevokeRole_WithNullRole_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokeRole(null!, revokedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.RoleRequired");
    }

    [Fact]
    public void RevokeRole_WithEmptyRevokedBy_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());

        // Act
        var result = user.RevokeRole(role, Guid.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.InvalidRevokedBy");
    }

    [Fact]
    public void RevokeRole_WithUnassignedRole_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokeRole(role, revokedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Role.NotAssigned");
    }

    [Fact]
    public void RevokeRole_WithSystemRole_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var systemRole = CreateValidRole("SystemAdmin", isSystemRole: true);
        user.AssignRole(systemRole, Guid.NewGuid());

        // Act
        var result = user.RevokeRole(systemRole, Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.UserRole.CannotRevokeSystemRole");
    }

    [Fact]
    public void RevokeRole_AlreadyRevoked_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());
        user.RevokeRole(role, Guid.NewGuid());

        // Act
        var result = user.RevokeRole(role, Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Role.NotAssigned");
    }

    #endregion

    #region GetActiveRoles Tests

    [Fact]
    public void GetActiveRoles_WithNoRoles_ShouldReturnEmptyCollection()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var activeRoles = user.GetActiveRoles();

        // Assert
        activeRoles.Should().BeEmpty();
    }

    [Fact]
    public void GetActiveRoles_WithAssignedRoles_ShouldReturnAllActiveRoles()
    {
        // Arrange
        var user = CreateValidUser();
        var adminRole = CreateValidRole("Admin");
        var moderatorRole = CreateValidRole("Moderator");
        user.AssignRole(adminRole, Guid.NewGuid());
        user.AssignRole(moderatorRole, Guid.NewGuid());

        // Act
        var activeRoles = user.GetActiveRoles();

        // Assert
        activeRoles.Should().HaveCount(2);
        activeRoles.Should().Contain(r => r.Name == "Admin");
        activeRoles.Should().Contain(r => r.Name == "Moderator");
    }

    [Fact]
    public void GetActiveRoles_WithRevokedRoles_ShouldExcludeRevokedRoles()
    {
        // Arrange
        var user = CreateValidUser();
        var adminRole = CreateValidRole("Admin");
        var moderatorRole = CreateValidRole("Moderator");
        user.AssignRole(adminRole, Guid.NewGuid());
        user.AssignRole(moderatorRole, Guid.NewGuid());
        user.RevokeRole(adminRole, Guid.NewGuid());

        // Act
        var activeRoles = user.GetActiveRoles();

        // Assert
        activeRoles.Should().HaveCount(1);
        activeRoles.Should().Contain(r => r.Name == "Moderator");
        activeRoles.Should().NotContain(r => r.Name == "Admin");
    }

    [Fact]
    public void GetActiveRoles_ShouldReturnReadOnlyCollection()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        user.AssignRole(role, Guid.NewGuid());

        // Act
        var activeRoles = user.GetActiveRoles();

        // Assert
        activeRoles.Should().BeAssignableTo<IReadOnlyCollection<Role>>();
    }

    #endregion

    #region Role Management Workflow Tests

    [Fact]
    public void RoleManagementWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var adminRole = CreateValidRole("Admin");
        var moderatorRole = CreateValidRole("Moderator");
        var assignedBy = Guid.NewGuid();
        var revokedBy = Guid.NewGuid();

        // Act & Assert - Assign first role
        user.AssignRole(adminRole, assignedBy).IsSuccess.Should().BeTrue();
        user.HasRole(adminRole).Should().BeTrue();
        user.GetActiveRoles().Should().HaveCount(1);

        // Act & Assert - Assign second role
        user.AssignRole(moderatorRole, assignedBy).IsSuccess.Should().BeTrue();
        user.HasRole(moderatorRole).Should().BeTrue();
        user.GetActiveRoles().Should().HaveCount(2);

        // Act & Assert - Revoke first role
        user.RevokeRole(adminRole, revokedBy).IsSuccess.Should().BeTrue();
        user.HasRole(adminRole).Should().BeFalse();
        user.GetActiveRoles().Should().HaveCount(1);
        user.GetActiveRoles().Should().Contain(r => r.Name == "Moderator");
    }

    [Fact]
    public void RoleManagement_ReassignAfterRevoke_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var role = CreateValidRole();
        var assignedBy = Guid.NewGuid();

        // Act & Assert - Assign
        user.AssignRole(role, assignedBy).IsSuccess.Should().BeTrue();
        user.HasRole(role).Should().BeTrue();

        // Act & Assert - Revoke
        user.RevokeRole(role, assignedBy).IsSuccess.Should().BeTrue();
        user.HasRole(role).Should().BeFalse();

        // Act & Assert - Reassign (should work, as it's a new assignment)
        user.AssignRole(role, assignedBy).IsSuccess.Should().BeTrue();
        user.HasRole(role).Should().BeTrue();
        user.UserRoles.Count(ur => ur.IsValid()).Should().Be(1);
    }

    #endregion
}
