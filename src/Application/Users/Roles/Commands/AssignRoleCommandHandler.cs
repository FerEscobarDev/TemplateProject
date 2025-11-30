using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Roles.Commands;

internal sealed class AssignRoleCommandHandler(
    IUserRepository userRepository,
    IUserRoleRepository userRoleRepository,
    IRoleAssignmentDomainService roleAssignmentDomainService,
    IUnitOfWork unitOfWork) : ICommandHandler<AssignRoleCommand>
{
    public async Task<Result> Handle(AssignRoleCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Get target user
        var targetUser = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (targetUser is null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Get assigning user
        var assigningUser = await userRepository.GetByIdAsync(command.AssignedBy, cancellationToken);
        if (assigningUser is null)
            return Result.Failure(UserErrors.NotFound(command.AssignedBy));

        // 3. Create role value object
        var roleResult = Role.Create(command.RoleName, command.RoleDescription, command.IsSystemRole);
        if (roleResult.IsFailure)
            return Result.Failure(roleResult.Error);

        var role = roleResult.Value;

        // 4. Get current user roles for validation
        var targetUserRoles = await userRoleRepository.GetUserRoleNamesAsync(command.UserId, cancellationToken);
        var assigningUserRoles = await userRoleRepository.GetUserRoleNamesAsync(command.AssignedBy, cancellationToken);

        // 5. Validate if role can be assigned using domain service
        var canAssignResult = roleAssignmentDomainService.CanAssignRole(
            role,
            assigningUser,
            targetUser,
            targetUserRoles,
            assigningUserRoles);

        if (canAssignResult.IsFailure)
            return Result.Failure(canAssignResult.Error);

        // 6. Create UserRole entity
        var userRoleResult = UserRole.Assign(command.UserId, role, command.AssignedBy);
        if (userRoleResult.IsFailure)
            return Result.Failure(userRoleResult.Error);

        // 7. Add to repository and save
        await userRoleRepository.AddAsync(userRoleResult.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
