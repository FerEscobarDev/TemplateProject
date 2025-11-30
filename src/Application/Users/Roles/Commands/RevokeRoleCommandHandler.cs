using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Roles.Commands;

internal sealed class RevokeRoleCommandHandler(
    IUserRepository userRepository,
    IUserRoleRepository userRoleRepository,
    IRoleAssignmentDomainService roleAssignmentDomainService,
    IUnitOfWork unitOfWork) : ICommandHandler<RevokeRoleCommand>
{
    public async Task<Result> Handle(RevokeRoleCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Get target user
        var targetUser = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (targetUser is null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Get revoking user
        var revokingUser = await userRepository.GetByIdAsync(command.RevokedBy, cancellationToken);
        if (revokingUser is null)
            return Result.Failure(UserErrors.NotFound(command.RevokedBy));

        // 3. Get the active user role to revoke
        var userRole = await userRoleRepository.GetActiveUserRoleAsync(
            command.UserId, command.RoleName, cancellationToken);

        if (userRole is null)
            return Result.Failure(Error.Problem(
                "Users.RoleAssignment.RoleNotAssigned",
                $"User does not have the '{command.RoleName}' role assigned or it's already revoked."));

        // 4. Get current user roles for validation
        var targetUserRoles = await userRoleRepository.GetUserRoleNamesAsync(command.UserId, cancellationToken);
        var revokingUserRoles = await userRoleRepository.GetUserRoleNamesAsync(command.RevokedBy, cancellationToken);

        // 5. Validate if role can be revoked using domain service
        var canRevokeResult = roleAssignmentDomainService.CanRevokeRole(
            userRole.Role,
            revokingUser,
            targetUser,
            targetUserRoles,
            revokingUserRoles);

        if (canRevokeResult.IsFailure)
            return Result.Failure(canRevokeResult.Error);

        // 6. Revoke the role using domain logic
        var revokeResult = userRole.Revoke(command.RevokedBy);
        if (revokeResult.IsFailure)
            return Result.Failure(revokeResult.Error);

        // 7. Update repository and save
        await userRoleRepository.UpdateAsync(userRole, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
