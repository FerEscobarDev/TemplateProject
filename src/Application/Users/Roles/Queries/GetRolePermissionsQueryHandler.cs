using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Roles.Queries;

internal sealed class GetRolePermissionsQueryHandler(
    IUserRepository userRepository,
    IUserRoleRepository userRoleRepository,
    IUserPermissionRepository userPermissionRepository) : IQueryHandler<GetRolePermissionsQuery, RolePermissionsResponse>
{
    public async Task<Result<RolePermissionsResponse>> Handle(GetRolePermissionsQuery query, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<RolePermissionsResponse>(UserErrors.NotFound(query.UserId));

        // 2. Get active user roles
        var activeUserRoles = await userRoleRepository.GetActiveByUserIdAsync(query.UserId, cancellationToken);
        var activeRoleNames = activeUserRoles.Select(ur => ur.Role.Name).ToList();

        // 3. Get user permissions (directly granted)
        var userPermissions = await userPermissionRepository.GetByUserIdAsync(query.UserId, cancellationToken);

        // 4. Build permission DTOs with user information
        var permissionDtos = new List<UserPermissionDto>();

        foreach (var userPermission in userPermissions)
        {
            // Get granted by user information
            var grantedByUser = await userRepository.GetByIdAsync(userPermission.GrantedBy, cancellationToken);
            var grantedByName = grantedByUser?.GetFullName() ?? "Unknown User";

            // Get revoked by user information if applicable
            string? revokedByName = null;
            if (userPermission.RevokedBy.HasValue)
            {
                var revokedByUser = await userRepository.GetByIdAsync(userPermission.RevokedBy.Value, cancellationToken);
                revokedByName = revokedByUser?.GetFullName() ?? "Unknown User";
            }

            var permissionDto = new UserPermissionDto(
                userPermission.Id,
                userPermission.Permission.Name,
                userPermission.Permission.Category,
                userPermission.Permission.Description,
                userPermission.Permission.GetFullName(),
                userPermission.IsActive,
                userPermission.GrantedAt,
                grantedByName,
                userPermission.RevokedAt,
                revokedByName);

            permissionDtos.Add(permissionDto);
        }

        // 5. Build effective permissions list (active direct permissions + role-based permissions)
        var effectivePermissions = new List<string>();

        // Add active direct permissions
        effectivePermissions.AddRange(
            userPermissions
                .Where(up => up.IsActive)
                .Select(up => up.Permission.GetFullName()));

        // In a real implementation, you would also add permissions that come from roles
        // For now, we'll just include the role names as "permissions"
        effectivePermissions.AddRange(activeRoleNames.Select(role => $"role.{role}"));

        // 6. Create response
        var response = new RolePermissionsResponse(
            user.Id,
            user.Email.Value,
            user.GetFullName(),
            activeRoleNames.AsReadOnly(),
            permissionDtos.AsReadOnly(),
            effectivePermissions.Distinct().ToList().AsReadOnly());

        return Result.Success(response);
    }
}
