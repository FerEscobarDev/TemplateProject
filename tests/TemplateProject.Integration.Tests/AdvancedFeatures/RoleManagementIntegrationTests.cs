using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Users.Roles.Commands;
using TemplateProject.Application.Users.Roles.Queries;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Integration.Tests.Infrastructure;
using TemplateProject.SharedKernel;

namespace TemplateProject.Integration.Tests.AdvancedFeatures;

/// <summary>
/// Integration tests for Role Management features.
/// Tests role assignment, permission granting, and role-based access control.
/// </summary>
public class RoleManagementIntegrationTests : IntegrationTestBase
{
    public RoleManagementIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    #region Test 1-3: Role Assignment

    [Fact]
    public async Task AssignRole_WithValidRole_ShouldSucceed()
    {
        // Arrange: Create user and admin user
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        var command = new AssignRoleCommand(
            UserId: user.Id,
            RoleName: "Moderator",
            RoleDescription: "Moderator role with content management permissions",
            IsSystemRole: false,
            AssignedBy: adminUser.Id
        );

        // Act: Assign role
        var response = await Client.PostAsJsonAsync("/api/users/roles/assign", command);

        // Assert: Verify response and database state
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify role assigned in database
        var userRole = await DbContext.UserRoles
            .Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.UserId == user.Id && ur.Role.Name == "Moderator");

        userRole.Should().NotBeNull();
        userRole!.Role.Name.Should().Be("Moderator");
        userRole.Role.Description.Should().Be("Moderator role with content management permissions");
        userRole.IsActive.Should().BeTrue();
        userRole.AssignedBy.Should().Be(adminUser.Id);
    }

    [Fact]
    public async Task AssignRole_ToNonExistentUser_ShouldReturnNotFound()
    {
        // Arrange: Create admin user only
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");
        var nonExistentUserId = Guid.NewGuid();

        var command = new AssignRoleCommand(
            UserId: nonExistentUserId,
            RoleName: "Moderator",
            RoleDescription: "Moderator role",
            IsSystemRole: false,
            AssignedBy: adminUser.Id
        );

        // Act: Attempt to assign role to non-existent user
        var response = await Client.PostAsJsonAsync("/api/users/roles/assign", command);

        // Assert: Verify 404 NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AssignRole_WithInvalidRoleName_ShouldReturnBadRequest()
    {
        // Arrange: Create user and admin
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        var command = new AssignRoleCommand(
            UserId: user.Id,
            RoleName: "A", // Too short
            RoleDescription: "Invalid role",
            IsSystemRole: false,
            AssignedBy: adminUser.Id
        );

        // Act: Attempt to assign invalid role
        var response = await Client.PostAsJsonAsync("/api/users/roles/assign", command);

        // Assert: Verify 400 BadRequest
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Test 4-5: Role Revocation

    [Fact]
    public async Task RevokeRole_WithValidRole_ShouldSucceed()
    {
        // Arrange: Create user and admin, assign role first
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        // Assign role
        var roleResult = Role.Create("Moderator", "Moderator role", isSystemRole: false);
        var userRole = UserRole.Assign(user.Id, roleResult.Value, adminUser.Id);
        DbContext.UserRoles.Add(userRole.Value);
        await DbContext.SaveChangesAsync();

        var command = new RevokeRoleCommand(
            UserId: user.Id,
            RoleName: "Moderator",
            RevokedBy: adminUser.Id
        );

        // Act: Revoke role
        var response = await Client.PostAsJsonAsync("/api/users/roles/revoke", command);

        // Assert: Verify response and database state
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify role revoked in database
        var revokedUserRole = await DbContext.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == user.Id && ur.Role.Name == "Moderator");

        revokedUserRole.Should().NotBeNull();
        revokedUserRole!.IsActive.Should().BeFalse();
        revokedUserRole.RevokedAt.Should().NotBeNull();
        revokedUserRole.RevokedBy.Should().Be(adminUser.Id);
    }

    [Fact]
    public async Task RevokeRole_ThatUserDoesNotHave_ShouldReturnNotFound()
    {
        // Arrange: Create user without any roles
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        var command = new RevokeRoleCommand(
            UserId: user.Id,
            RoleName: "NonExistentRole",
            RevokedBy: adminUser.Id
        );

        // Act: Attempt to revoke role user doesn't have
        var response = await Client.PostAsJsonAsync("/api/users/roles/revoke", command);

        // Assert: Verify 404 NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Test 6-7: Permission Granting

    [Fact]
    public async Task GrantPermission_WithValidPermission_ShouldSucceed()
    {
        // Arrange: Create user and admin
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        var command = new GrantPermissionCommand(
            UserId: user.Id,
            PermissionName: "EditPosts",
            PermissionCategory: "Content",
            PermissionDescription: "Permission to edit posts",
            GrantedBy: adminUser.Id
        );

        // Act: Grant permission
        var response = await Client.PostAsJsonAsync("/api/users/roles/grant-permission", command);

        // Assert: Verify response and database state
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify permission granted in database
        var userPermission = await DbContext.UserPermissions
            .Include(up => up.Permission)
            .FirstOrDefaultAsync(up => up.UserId == user.Id && up.Permission.Name == "EditPosts");

        userPermission.Should().NotBeNull();
        userPermission!.Permission.Name.Should().Be("EditPosts");
        userPermission.Permission.Category.Should().Be("Content");
        userPermission.IsActive.Should().BeTrue();
        userPermission.GrantedBy.Should().Be(adminUser.Id);
    }

    [Fact]
    public async Task GrantPermission_ToNonExistentUser_ShouldReturnNotFound()
    {
        // Arrange: Create admin user only
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");
        var nonExistentUserId = Guid.NewGuid();

        var command = new GrantPermissionCommand(
            UserId: nonExistentUserId,
            PermissionName: "EditPosts",
            PermissionCategory: "Content",
            PermissionDescription: "Permission to edit posts",
            GrantedBy: adminUser.Id
        );

        // Act: Attempt to grant permission to non-existent user
        var response = await Client.PostAsJsonAsync("/api/users/roles/grant-permission", command);

        // Assert: Verify 404 NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Test 8-9: Query User Roles

    [Fact]
    public async Task GetUserRoles_WithMultipleRoles_ShouldReturnAllActiveRoles()
    {
        // Arrange: Create user and assign multiple roles
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        // Assign multiple roles
        var moderatorRole = Role.Create("Moderator", "Moderator role", isSystemRole: false);
        var editorRole = Role.Create("Editor", "Editor role", isSystemRole: false);

        var userRole1 = UserRole.Assign(user.Id, moderatorRole.Value, adminUser.Id);
        var userRole2 = UserRole.Assign(user.Id, editorRole.Value, adminUser.Id);

        DbContext.UserRoles.AddRange(userRole1.Value, userRole2.Value);
        await DbContext.SaveChangesAsync();

        // Act: Query user roles
        var response = await Client.GetAsync($"/api/users/roles/{user.Id}");

        // Assert: Verify response
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<UserRolesResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.UserEmail.Should().Be("user@example.com");
        result.Roles.Should().HaveCount(2);
        result.Roles.Should().Contain(r => r.RoleName == "Moderator");
        result.Roles.Should().Contain(r => r.RoleName == "Editor");
        result.Roles.Should().OnlyContain(r => r.IsActive);
    }

    [Fact]
    public async Task GetUserRoles_ForUserWithNoRoles_ShouldReturnEmptyList()
    {
        // Arrange: Create user without roles
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");

        // Act: Query user roles
        var response = await Client.GetAsync($"/api/users/roles/{user.Id}");

        // Assert: Verify response
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<UserRolesResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.Roles.Should().BeEmpty();
    }

    #endregion

    #region Test 10-12: Query Effective Permissions

    [Fact]
    public async Task GetEffectivePermissions_WithRolesAndDirectPermissions_ShouldReturnCombined()
    {
        // Arrange: Create user and assign roles + direct permissions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        // Assign role
        var moderatorRole = Role.Create("Moderator", "Moderator role", isSystemRole: false);
        var userRole = UserRole.Assign(user.Id, moderatorRole.Value, adminUser.Id);
        DbContext.UserRoles.Add(userRole.Value);

        // Grant direct permission
        var permission = Permission.Create("EditPosts", "Content", "Permission to edit posts");
        var userPermission = UserPermission.Grant(user.Id, permission.Value, adminUser.Id);
        DbContext.UserPermissions.Add(userPermission.Value);

        await DbContext.SaveChangesAsync();

        // Act: Query effective permissions
        var response = await Client.GetAsync($"/api/users/roles/{user.Id}/permissions");

        // Assert: Verify response
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<RolePermissionsResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.ActiveRoles.Should().Contain("Moderator");
        result.DirectPermissions.Should().HaveCount(1);
        result.DirectPermissions.Should().Contain(p => p.PermissionName == "EditPosts");
    }

    [Fact]
    public async Task GetEffectivePermissions_ForNonExistentUser_ShouldReturnNotFound()
    {
        // Arrange: Non-existent user ID
        var nonExistentUserId = Guid.NewGuid();

        // Act: Query permissions for non-existent user
        var response = await Client.GetAsync($"/api/users/roles/{nonExistentUserId}/permissions");

        // Assert: Verify 404 NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AssignRole_Duplicate_ShouldReturnConflict()
    {
        // Arrange: Create user and assign role
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var adminUser = await SeedUserAsync(email: "admin@example.com", username: "adminuser");

        // Assign role first time
        var roleResult = Role.Create("Moderator", "Moderator role", isSystemRole: false);
        var userRole = UserRole.Assign(user.Id, roleResult.Value, adminUser.Id);
        DbContext.UserRoles.Add(userRole.Value);
        await DbContext.SaveChangesAsync();

        // Attempt to assign same role again
        var command = new AssignRoleCommand(
            UserId: user.Id,
            RoleName: "Moderator",
            RoleDescription: "Moderator role",
            IsSystemRole: false,
            AssignedBy: adminUser.Id
        );

        // Act: Assign duplicate role
        var response = await Client.PostAsJsonAsync("/api/users/roles/assign", command);

        // Assert: Verify 409 Conflict
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    #endregion
}
