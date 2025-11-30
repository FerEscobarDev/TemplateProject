using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Roles.Commands;

internal sealed class GrantPermissionCommandHandler(
    IUserRepository userRepository,
    IUserPermissionRepository userPermissionRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<GrantPermissionCommand>
{
    public async Task<Result> Handle(GrantPermissionCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Get target user
        var targetUser = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (targetUser is null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Get granting user
        var grantingUser = await userRepository.GetByIdAsync(command.GrantedBy, cancellationToken);
        if (grantingUser is null)
            return Result.Failure(UserErrors.NotFound(command.GrantedBy));

        // 3. Create permission value object
        var permissionResult = Permission.Create(
            command.PermissionName,
            command.PermissionCategory,
            command.PermissionDescription);

        if (permissionResult.IsFailure)
            return Result.Failure(permissionResult.Error);

        var permission = permissionResult.Value;

        // 4. Check if user already has this permission
        var hasPermission = await userPermissionRepository.HasActivePermissionAsync(
            command.UserId,
            command.PermissionName,
            command.PermissionCategory,
            cancellationToken);

        if (hasPermission)
        {
            return Result.Failure(Error.Conflict(
                "Users.Permission.AlreadyGranted",
                $"User already has the '{permission.GetFullName()}' permission granted."));
        }

        // 5. Create UserPermission entity
        var userPermissionResult = UserPermission.Grant(command.UserId, permission, command.GrantedBy);
        if (userPermissionResult.IsFailure)
            return Result.Failure(userPermissionResult.Error);

        // 6. Add to repository and save
        await userPermissionRepository.AddAsync(userPermissionResult.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
