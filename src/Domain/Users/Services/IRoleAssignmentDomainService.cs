using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

/// <summary>
/// Domain service interface for role assignment business logic and validations.
/// </summary>
public interface IRoleAssignmentDomainService
{
    /// <summary>
    /// Validates whether a role can be assigned to a target user by an assigning user.
    /// </summary>
    /// <param name="roleToAssign">The role to assign.</param>
    /// <param name="assigningUser">The user performing the assignment.</param>
    /// <param name="targetUser">The user receiving the role.</param>
    /// <param name="targetUserCurrentRoles">Current roles of the target user.</param>
    /// <param name="assigningUserRoles">Roles of the assigning user.</param>
    /// <returns>A Result indicating success or failure with error details.</returns>
    Result CanAssignRole(
        Role roleToAssign,
        User assigningUser,
        User targetUser,
        IEnumerable<string> targetUserCurrentRoles,
        IEnumerable<string> assigningUserRoles);

    /// <summary>
    /// Validates the role hierarchy to ensure the assigning user has permissions.
    /// </summary>
    /// <param name="roleToAssign">The role to validate.</param>
    /// <param name="assigningUserRoles">Roles of the assigning user.</param>
    /// <returns>A Result indicating success or failure with error details.</returns>
    Result ValidateRoleHierarchy(
        Role roleToAssign,
        IEnumerable<string> assigningUserRoles);

    /// <summary>
    /// Validates whether a role can be revoked from a target user by a revoking user.
    /// </summary>
    /// <param name="roleToRevoke">The role to revoke.</param>
    /// <param name="revokingUser">The user performing the revocation.</param>
    /// <param name="targetUser">The user losing the role.</param>
    /// <param name="targetUserCurrentRoles">Current roles of the target user.</param>
    /// <param name="revokingUserRoles">Roles of the revoking user.</param>
    /// <returns>A Result indicating success or failure with error details.</returns>
    Result CanRevokeRole(
        Role roleToRevoke,
        User revokingUser,
        User targetUser,
        IEnumerable<string> targetUserCurrentRoles,
        IEnumerable<string> revokingUserRoles);
}
