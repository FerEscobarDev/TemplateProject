using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

public class RoleAssignmentDomainService : IRoleAssignmentDomainService
{
    // Predefined system roles that have hierarchy restrictions
    private static readonly HashSet<string> SystemRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin",
        "SuperAdmin",
        "SystemUser"
    };

    // Role hierarchy levels (lower number = higher privilege)
    private static readonly Dictionary<string, int> RoleHierarchy = new(StringComparer.OrdinalIgnoreCase)
    {
        { "SuperAdmin", 1 },
        { "Admin", 2 },
        { "Moderator", 3 },
        { "User", 4 },
        { "Guest", 5 }
    };

    public Result CanAssignRole(Role roleToAssign, User assigningUser, User targetUser, IEnumerable<string> targetUserCurrentRoles, IEnumerable<string> assigningUserRoles)
    {
        if (roleToAssign == null)
            return Result.Failure(UserErrors.UserRole.RoleRequired());

        if (assigningUser == null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.AssigningUserRequired",
                "Assigning user is required."));

        if (targetUser == null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.TargetUserRequired",
                "Target user is required."));

        // Cannot assign role to yourself (except for specific scenarios)
        if (assigningUser.Id == targetUser.Id && roleToAssign.IsSystemRole)
        {
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.CannotAssignSystemRoleToSelf",
                "Cannot assign system roles to yourself."));
        }

        // Validate role hierarchy permissions
        var hierarchyValidation = ValidateRoleHierarchy(roleToAssign, assigningUserRoles);
        if (hierarchyValidation.IsFailure)
            return hierarchyValidation;

        // Check if target user already has the role
        if (targetUserCurrentRoles.Any(r => string.Equals(r, roleToAssign.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure(Error.Conflict(
                "Users.RoleAssignment.RoleAlreadyAssigned",
                $"User already has the '{roleToAssign.Name}' role assigned."));
        }

        // Additional business rules can be added here
        return Result.Success();
    }

    public Result ValidateRoleHierarchy(Role roleToAssign, IEnumerable<string> assigningUserRoles)
    {
        if (roleToAssign == null)
            return Result.Failure(UserErrors.UserRole.RoleRequired());

        if (assigningUserRoles == null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.AssigningUserRolesRequired",
                "Assigning user roles are required."));

        // System roles require special permissions
        if (roleToAssign.IsSystemRole && !HasSystemRolePermissions(assigningUserRoles))
        {
            return Result.Failure(Error.Unauthorized(
                "Users.RoleAssignment.InsufficientPermissions",
                "Insufficient permissions to assign system roles."));
        }

        // Check role hierarchy if both roles are in the hierarchy
        if (RoleHierarchy.ContainsKey(roleToAssign.Name))
        {
            var assigningUserMaxLevel = GetMaxRoleLevel(assigningUserRoles);
            var targetRoleLevel = RoleHierarchy[roleToAssign.Name];

            // Can only assign roles at same level or lower privilege
            if (targetRoleLevel <= assigningUserMaxLevel)
            {
                return Result.Failure(Error.Unauthorized(
                    "Users.RoleAssignment.InsufficientHierarchyLevel",
                    $"Cannot assign role '{roleToAssign.Name}' - insufficient hierarchy level."));
            }
        }

        return Result.Success();
    }

    public Result CanRevokeRole(Role roleToRevoke, User revokingUser, User targetUser, IEnumerable<string> targetUserCurrentRoles, IEnumerable<string> revokingUserRoles)
    {
        if (roleToRevoke == null)
            return Result.Failure(UserErrors.UserRole.RoleRequired());

        if (revokingUser == null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.RevokingUserRequired",
                "Revoking user is required."));

        if (targetUser == null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.TargetUserRequired",
                "Target user is required."));

        // Cannot revoke system roles without proper permissions
        if (roleToRevoke.IsSystemRole && !HasSystemRolePermissions(revokingUserRoles))
        {
            return Result.Failure(Error.Unauthorized(
                "Users.RoleAssignment.CannotRevokeSystemRole",
                "Insufficient permissions to revoke system roles."));
        }

        // Cannot revoke roles from yourself in certain scenarios
        if (revokingUser.Id == targetUser.Id && IsProtectedSelfRole(roleToRevoke.Name))
        {
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.CannotRevokeSelfRole",
                "Cannot revoke this role from yourself."));
        }

        // Check if user actually has the role
        if (!targetUserCurrentRoles.Any(r => string.Equals(r, roleToRevoke.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.RoleNotAssigned",
                $"User does not have the '{roleToRevoke.Name}' role assigned."));
        }

        return Result.Success();
    }

    private int GetMaxRoleLevel(IEnumerable<string> userRoles)
    {
        var minLevel = int.MaxValue;

        foreach (var roleName in userRoles)
        {
            if (RoleHierarchy.TryGetValue(roleName, out var level))
            {
                minLevel = Math.Min(minLevel, level);
            }
        }

        return minLevel == int.MaxValue ? int.MaxValue : minLevel;
    }

    private static bool HasSystemRolePermissions(IEnumerable<string> userRoles)
    {
        return userRoles.Any(role => SystemRoles.Contains(role));
    }

    private static bool IsProtectedSelfRole(string roleName)
    {
        // Prevent users from removing their own admin/system roles
        return SystemRoles.Contains(roleName);
    }
}
