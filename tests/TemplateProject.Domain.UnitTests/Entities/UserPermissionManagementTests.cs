using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity permission management functionality.
/// </summary>
public class UserPermissionManagementTests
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

    private Permission CreateValidPermission(string name = "users.read", string category = "Users")
    {
        return Permission.Create(name, category, $"{name} permission").Value;
    }

    #region GrantPermission Tests

    [Fact]
    public void GrantPermission_WithValidPermission_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        var grantedBy = Guid.NewGuid();

        // Act
        var result = user.GrantPermission(permission, grantedBy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.UserPermissions.Should().HaveCount(1);
    }

    [Fact]
    public void GrantPermission_WithNullPermission_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var grantedBy = Guid.NewGuid();

        // Act
        var result = user.GrantPermission(null!, grantedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.PermissionRequired");
    }

    [Fact]
    public void GrantPermission_WithEmptyGrantedBy_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();

        // Act
        var result = user.GrantPermission(permission, Guid.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.InvalidGrantedBy");
    }

    [Fact]
    public void GrantPermission_ToInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        var permission = CreateValidPermission();
        var grantedBy = Guid.NewGuid();

        // Act
        var result = user.GrantPermission(permission, grantedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.InactiveUser");
    }

    [Fact]
    public void GrantPermission_DuplicatePermission_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        var grantedBy = Guid.NewGuid();
        user.GrantPermission(permission, grantedBy);

        // Act
        var result = user.GrantPermission(permission, grantedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.AlreadyGranted");
    }

    [Fact]
    public void GrantPermission_MultiplePermissions_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var readPermission = CreateValidPermission("users.read", "Users");
        var writePermission = CreateValidPermission("users.write", "Users");
        var grantedBy = Guid.NewGuid();

        // Act
        user.GrantPermission(readPermission, grantedBy);
        user.GrantPermission(writePermission, grantedBy);

        // Assert
        user.UserPermissions.Should().HaveCount(2);
        user.HasPermission(readPermission).Should().BeTrue();
        user.HasPermission(writePermission).Should().BeTrue();
    }

    #endregion

    #region HasPermission Tests

    [Fact]
    public void HasPermission_WithGrantedPermission_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());

        // Act & Assert
        user.HasPermission(permission).Should().BeTrue();
    }

    [Fact]
    public void HasPermission_WithUngrantedPermission_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var grantedPermission = CreateValidPermission("users.read", "Users");
        var ungrantedPermission = CreateValidPermission("users.write", "Users");
        user.GrantPermission(grantedPermission, Guid.NewGuid());

        // Act & Assert
        user.HasPermission(ungrantedPermission).Should().BeFalse();
    }

    [Fact]
    public void HasPermission_WithNullPermission_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasPermission(null!).Should().BeFalse();
    }

    [Fact]
    public void HasPermission_WithRevokedPermission_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());
        user.RevokePermission(permission, Guid.NewGuid());

        // Act & Assert
        user.HasPermission(permission).Should().BeFalse();
    }

    [Fact]
    public void HasPermission_IsCaseInsensitive()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission("users.read", "Users");
        user.GrantPermission(permission, Guid.NewGuid());
        var permissionWithDifferentCase = CreateValidPermission("USERS.READ", "Users");

        // Act & Assert
        user.HasPermission(permissionWithDifferentCase).Should().BeTrue();
    }

    #endregion

    #region RevokePermission Tests

    [Fact]
    public void RevokePermission_WithGrantedPermission_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokePermission(permission, revokedBy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.HasPermission(permission).Should().BeFalse();
    }

    [Fact]
    public void RevokePermission_WithNullPermission_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokePermission(null!, revokedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.PermissionRequired");
    }

    [Fact]
    public void RevokePermission_WithEmptyRevokedBy_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());

        // Act
        var result = user.RevokePermission(permission, Guid.Empty);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.InvalidRevokedBy");
    }

    [Fact]
    public void RevokePermission_WithUngrantedPermission_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        var revokedBy = Guid.NewGuid();

        // Act
        var result = user.RevokePermission(permission, revokedBy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.NotGranted");
    }

    [Fact]
    public void RevokePermission_AlreadyRevoked_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());
        user.RevokePermission(permission, Guid.NewGuid());

        // Act
        var result = user.RevokePermission(permission, Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Permission.NotGranted");
    }

    #endregion

    #region GetEffectivePermissions Tests

    [Fact]
    public void GetEffectivePermissions_WithNoPermissions_ShouldReturnEmptyCollection()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var effectivePermissions = user.GetEffectivePermissions();

        // Assert
        effectivePermissions.Should().BeEmpty();
    }

    [Fact]
    public void GetEffectivePermissions_WithGrantedPermissions_ShouldReturnAllActivePermissions()
    {
        // Arrange
        var user = CreateValidUser();
        var readPermission = CreateValidPermission("users.read", "Users");
        var writePermission = CreateValidPermission("users.write", "Users");
        user.GrantPermission(readPermission, Guid.NewGuid());
        user.GrantPermission(writePermission, Guid.NewGuid());

        // Act
        var effectivePermissions = user.GetEffectivePermissions();

        // Assert
        effectivePermissions.Should().HaveCount(2);
        effectivePermissions.Should().Contain(p => p.Name == "users.read");
        effectivePermissions.Should().Contain(p => p.Name == "users.write");
    }

    [Fact]
    public void GetEffectivePermissions_WithRevokedPermissions_ShouldExcludeRevokedPermissions()
    {
        // Arrange
        var user = CreateValidUser();
        var readPermission = CreateValidPermission("users.read", "Users");
        var writePermission = CreateValidPermission("users.write", "Users");
        user.GrantPermission(readPermission, Guid.NewGuid());
        user.GrantPermission(writePermission, Guid.NewGuid());
        user.RevokePermission(readPermission, Guid.NewGuid());

        // Act
        var effectivePermissions = user.GetEffectivePermissions();

        // Assert
        effectivePermissions.Should().HaveCount(1);
        effectivePermissions.Should().Contain(p => p.Name == "users.write");
        effectivePermissions.Should().NotContain(p => p.Name == "users.read");
    }

    [Fact]
    public void GetEffectivePermissions_ShouldReturnReadOnlyCollection()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        user.GrantPermission(permission, Guid.NewGuid());

        // Act
        var effectivePermissions = user.GetEffectivePermissions();

        // Assert
        effectivePermissions.Should().BeAssignableTo<IReadOnlyCollection<Permission>>();
    }

    #endregion

    #region Permission Management Workflow Tests

    [Fact]
    public void PermissionManagementWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var readPermission = CreateValidPermission("users.read", "Users");
        var writePermission = CreateValidPermission("users.write", "Users");
        var grantedBy = Guid.NewGuid();
        var revokedBy = Guid.NewGuid();

        // Act & Assert - Grant first permission
        user.GrantPermission(readPermission, grantedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(readPermission).Should().BeTrue();
        user.GetEffectivePermissions().Should().HaveCount(1);

        // Act & Assert - Grant second permission
        user.GrantPermission(writePermission, grantedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(writePermission).Should().BeTrue();
        user.GetEffectivePermissions().Should().HaveCount(2);

        // Act & Assert - Revoke first permission
        user.RevokePermission(readPermission, revokedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(readPermission).Should().BeFalse();
        user.GetEffectivePermissions().Should().HaveCount(1);
        user.GetEffectivePermissions().Should().Contain(p => p.Name == "users.write");
    }

    [Fact]
    public void PermissionManagement_RegrantAfterRevoke_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var permission = CreateValidPermission();
        var grantedBy = Guid.NewGuid();

        // Act & Assert - Grant
        user.GrantPermission(permission, grantedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(permission).Should().BeTrue();

        // Act & Assert - Revoke
        user.RevokePermission(permission, grantedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(permission).Should().BeFalse();

        // Act & Assert - Regrant (should work, as it's a new grant)
        user.GrantPermission(permission, grantedBy).IsSuccess.Should().BeTrue();
        user.HasPermission(permission).Should().BeTrue();
        user.UserPermissions.Count(up => up.IsValid()).Should().Be(1);
    }

    [Fact]
    public void PermissionManagement_DifferentCategories_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var userPermission = CreateValidPermission("users.read", "Users");
        var rolePermission = CreateValidPermission("roles.read", "Roles");
        var permissionPermission = CreateValidPermission("permissions.read", "Permissions");
        var grantedBy = Guid.NewGuid();

        // Act
        user.GrantPermission(userPermission, grantedBy);
        user.GrantPermission(rolePermission, grantedBy);
        user.GrantPermission(permissionPermission, grantedBy);

        // Assert
        user.GetEffectivePermissions().Should().HaveCount(3);
        user.HasPermission(userPermission).Should().BeTrue();
        user.HasPermission(rolePermission).Should().BeTrue();
        user.HasPermission(permissionPermission).Should().BeTrue();
    }

    #endregion
}
