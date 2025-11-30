using FluentAssertions;
using FluentValidation.TestHelper;
using TemplateProject.Application.Users.Roles.Commands;

namespace TemplateProject.Application.UnitTests.Validators;

/// <summary>
/// Tests for role and permission management validators.
/// </summary>
public class RoleManagementValidatorsTests
{
    #region AssignRoleCommandValidator Tests

    public class AssignRoleCommandValidatorTests
    {
        private readonly AssignRoleCommandValidator _validator;

        public AssignRoleCommandValidatorTests()
        {
            _validator = new AssignRoleCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Administrator",
                RoleDescription: "System administrator role",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.Empty,
                RoleName: "Administrator",
                RoleDescription: "System administrator role",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required.");
        }

        [Fact]
        public void Validate_WithEmptyRoleName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "",
                RoleDescription: "System administrator role",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name is required.");
        }

        [Theory]
        [InlineData("a")] // Too short (1 character)
        public void Validate_WithTooShortRoleName_ShouldHaveValidationError(string roleName)
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: roleName,
                RoleDescription: "Description",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name must be between 2 and 50 characters.");
        }

        [Fact]
        public void Validate_WithTooLongRoleName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: new string('a', 51),
                RoleDescription: "Description",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name must be between 2 and 50 characters.");
        }

        [Theory]
        [InlineData("Admin Role")] // Contains space
        [InlineData("Admin@Role")] // Contains special character
        [InlineData("Admin!Role")] // Contains special character
        public void Validate_WithInvalidRoleNameCharacters_ShouldHaveValidationError(string roleName)
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: roleName,
                RoleDescription: "Description",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name can only contain letters, numbers, underscores, and hyphens.");
        }

        [Theory]
        [InlineData("Admin")]
        [InlineData("Admin_Role")]
        [InlineData("Admin-Role")]
        [InlineData("Admin123")]
        public void Validate_WithValidRoleNameFormats_ShouldNotHaveValidationError(string roleName)
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: roleName,
                RoleDescription: "Description",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.RoleName);
        }

        [Fact]
        public void Validate_WithEmptyRoleDescription_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Administrator",
                RoleDescription: "",
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleDescription)
                .WithErrorMessage("Role description is required.");
        }

        [Fact]
        public void Validate_WithTooLongRoleDescription_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Admin",
                RoleDescription: new string('a', 201),
                IsSystemRole: false,
                AssignedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleDescription)
                .WithErrorMessage("Role description cannot exceed 200 characters.");
        }

        [Fact]
        public void Validate_WithEmptyAssignedBy_ShouldHaveValidationError()
        {
            // Arrange
            var command = new AssignRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Admin",
                RoleDescription: "Description",
                IsSystemRole: false,
                AssignedBy: Guid.Empty
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.AssignedBy)
                .WithErrorMessage("Assigned by user ID is required.");
        }
    }

    #endregion

    #region RevokeRoleCommandValidator Tests

    public class RevokeRoleCommandValidatorTests
    {
        private readonly RevokeRoleCommandValidator _validator;

        public RevokeRoleCommandValidatorTests()
        {
            _validator = new RevokeRoleCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Administrator",
                RevokedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.Empty,
                RoleName: "Administrator",
                RevokedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required.");
        }

        [Fact]
        public void Validate_WithEmptyRoleName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "",
                RevokedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name is required.");
        }

        [Theory]
        [InlineData("a")] // Too short
        public void Validate_WithTooShortRoleName_ShouldHaveValidationError(string roleName)
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: roleName,
                RevokedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name must be between 2 and 50 characters.");
        }

        [Fact]
        public void Validate_WithTooLongRoleName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: new string('a', 51),
                RevokedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RoleName)
                .WithErrorMessage("Role name must be between 2 and 50 characters.");
        }

        [Fact]
        public void Validate_WithEmptyRevokedBy_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeRoleCommand(
                UserId: Guid.NewGuid(),
                RoleName: "Admin",
                RevokedBy: Guid.Empty
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RevokedBy)
                .WithErrorMessage("Revoked by user ID is required.");
        }
    }

    #endregion

    #region GrantPermissionCommandValidator Tests

    public class GrantPermissionCommandValidatorTests
    {
        private readonly GrantPermissionCommandValidator _validator;

        public GrantPermissionCommandValidatorTests()
        {
            _validator = new GrantPermissionCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: "Users",
                PermissionDescription: "Permission to create users",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.Empty,
                PermissionName: "user.create",
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required.");
        }

        [Fact]
        public void Validate_WithEmptyPermissionName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "",
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionName)
                .WithErrorMessage("Permission name is required.");
        }

        [Theory]
        [InlineData("ab")] // Too short (2 characters)
        public void Validate_WithTooShortPermissionName_ShouldHaveValidationError(string permissionName)
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: permissionName,
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionName)
                .WithErrorMessage("Permission name must be between 3 and 100 characters.");
        }

        [Fact]
        public void Validate_WithTooLongPermissionName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: new string('a', 101),
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionName)
                .WithErrorMessage("Permission name must be between 3 and 100 characters.");
        }

        [Theory]
        [InlineData("user create")] // Contains space
        [InlineData("user@create")] // Contains @ (not allowed)
        [InlineData("user!create")] // Contains ! (not allowed)
        public void Validate_WithInvalidPermissionNameCharacters_ShouldHaveValidationError(string permissionName)
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: permissionName,
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionName)
                .WithErrorMessage("Permission name can only contain letters, numbers, underscores, dots, and hyphens.");
        }

        [Theory]
        [InlineData("user.create")]
        [InlineData("user_create")]
        [InlineData("user-create")]
        [InlineData("user.management.create")]
        public void Validate_WithValidPermissionNameFormats_ShouldNotHaveValidationError(string permissionName)
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: permissionName,
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.PermissionName);
        }

        [Fact]
        public void Validate_WithEmptyPermissionCategory_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: "",
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionCategory)
                .WithErrorMessage("Permission category is required.");
        }

        [Fact]
        public void Validate_WithTooLongPermissionCategory_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: new string('a', 51),
                PermissionDescription: "Description",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionCategory)
                .WithErrorMessage("Permission category cannot exceed 50 characters.");
        }

        [Fact]
        public void Validate_WithEmptyPermissionDescription_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: "Users",
                PermissionDescription: "",
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionDescription)
                .WithErrorMessage("Permission description is required.");
        }

        [Fact]
        public void Validate_WithTooLongPermissionDescription_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: "Users",
                PermissionDescription: new string('a', 301),
                GrantedBy: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.PermissionDescription)
                .WithErrorMessage("Permission description cannot exceed 300 characters.");
        }

        [Fact]
        public void Validate_WithEmptyGrantedBy_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GrantPermissionCommand(
                UserId: Guid.NewGuid(),
                PermissionName: "user.create",
                PermissionCategory: "Users",
                PermissionDescription: "Description",
                GrantedBy: Guid.Empty
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GrantedBy)
                .WithErrorMessage("Granted by user ID is required.");
        }
    }

    #endregion
}
