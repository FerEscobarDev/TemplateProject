using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Infrastructure.Authorization;

/// <summary>
/// Authorization handler that validates user permissions for protected resources.
/// This handler works with the HasPermissionAttribute to enforce permission-based access control.
/// It supports both role-based permissions and direct permission grants.
/// </summary>
public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IUserPermissionRepository _userPermissionRepository;

    public PermissionAuthorizationHandler(
        IUserRoleRepository userRoleRepository,
        IUserPermissionRepository userPermissionRepository)
    {
        _userRoleRepository = userRoleRepository;
        _userPermissionRepository = userPermissionRepository;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // Ensure the user is authenticated
        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Fail();
            return;
        }

        // Get the user ID from claims
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            context.Fail();
            return;
        }

        try
        {
            // Check if user has the permission through direct assignment
            if (await HasDirectPermissionAsync(userId, requirement.Permission))
            {
                context.Succeed(requirement);
                return;
            }

            // Check if user has the permission through role assignment
            if (await HasRoleBasedPermissionAsync(userId, requirement.Permission))
            {
                context.Succeed(requirement);
                return;
            }

            // Permission not found
            context.Fail();
        }
        catch (Exception)
        {
            // In case of any database or infrastructure error, deny access
            context.Fail();
        }
    }

    /// <summary>
    /// Checks if the user has the permission through direct assignment.
    /// </summary>
    private async Task<bool> HasDirectPermissionAsync(Guid userId, string permissionName)
    {
        // Parse permission name to extract category if it follows "category.permission" format
        var permissionParts = permissionName.Split('.', 2);
        var category = permissionParts.Length > 1 ? permissionParts[0] : "general";
        var permission = permissionParts.Length > 1 ? permissionParts[1] : permissionName;

        return await _userPermissionRepository.HasActivePermissionAsync(userId, permission, category);
    }

    /// <summary>
    /// Checks if the user has the permission through role assignment.
    /// This method checks if any of the user's active roles contain the required permission.
    /// </summary>
    private async Task<bool> HasRoleBasedPermissionAsync(Guid userId, string permissionName)
    {
        // TODO: Implement role-permission associations
        // For now, only direct permission grants are supported
        // This method will be enhanced when role-permission mappings are implemented
        await Task.CompletedTask;
        return false;
    }
}

/// <summary>
/// Authorization requirement that represents a specific permission needed to access a resource.
/// </summary>
public class PermissionRequirement : IAuthorizationRequirement
{
    /// <summary>
    /// The name of the permission required.
    /// </summary>
    public string Permission { get; }

    /// <summary>
    /// Initializes a new instance of the PermissionRequirement.
    /// </summary>
    /// <param name="permission">The name of the permission required</param>
    public PermissionRequirement(string permission)
    {
        Permission = permission ?? throw new ArgumentNullException(nameof(permission));
    }
}
