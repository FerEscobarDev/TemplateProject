using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Roles.Queries;

internal sealed class GetUserRolesQueryHandler(
    IUserRepository userRepository,
    IUserRoleRepository userRoleRepository) : IQueryHandler<GetUserRolesQuery, UserRolesResponse>
{
    public async Task<Result<UserRolesResponse>> Handle(GetUserRolesQuery query, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<UserRolesResponse>(UserErrors.NotFound(query.UserId));

        // 2. Get user roles
        var userRoles = await userRoleRepository.GetByUserIdAsync(query.UserId, cancellationToken);

        // 3. Get assigned/revoked by user information for each role
        var userRoleDtos = new List<UserRoleDto>();

        foreach (var userRole in userRoles)
        {
            // Get assigned by user information
            var assignedByUser = await userRepository.GetByIdAsync(userRole.AssignedBy, cancellationToken);
            var assignedByName = assignedByUser?.GetFullName() ?? "Unknown User";

            // Get revoked by user information if applicable
            string? revokedByName = null;
            if (userRole.RevokedBy.HasValue)
            {
                var revokedByUser = await userRepository.GetByIdAsync(userRole.RevokedBy.Value, cancellationToken);
                revokedByName = revokedByUser?.GetFullName() ?? "Unknown User";
            }

            var roleDto = new UserRoleDto(
                userRole.Id,
                userRole.Role.Name,
                userRole.Role.Description,
                userRole.Role.IsSystemRole,
                userRole.IsActive,
                userRole.AssignedAt,
                assignedByName,
                userRole.RevokedAt,
                revokedByName);

            userRoleDtos.Add(roleDto);
        }

        // 4. Create response
        var response = new UserRolesResponse(
            user.Id,
            user.Email.Value,
            user.GetFullName(),
            userRoleDtos.AsReadOnly());

        return Result.Success(response);
    }
}
