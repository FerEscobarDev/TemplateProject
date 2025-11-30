using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Entities;

public sealed class UserPermission : Entity
{
    private UserPermission() { } // Constructor privado para EF Core

    private UserPermission(Guid userId, Permission permission, Guid grantedBy)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Permission = permission;
        GrantedBy = grantedBy;
        GrantedAt = DateTime.UtcNow;
        IsActive = true;
    }

    public Guid UserId { get; private set; }
    public Permission Permission { get; private set; } = default!;
    public Guid GrantedBy { get; private set; }
    public DateTime GrantedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public Guid? RevokedBy { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<UserPermission> Grant(Guid userId, Permission permission, Guid grantedBy)
    {
        if (userId == Guid.Empty)
            return Result.Failure<UserPermission>(Error.Problem(
                "Users.UserPermission.InvalidUserId",
                "User ID cannot be empty."));

        if (permission == null)
            return Result.Failure<UserPermission>(Error.Problem(
                "Users.UserPermission.PermissionRequired",
                "Permission is required for granting."));

        if (grantedBy == Guid.Empty)
            return Result.Failure<UserPermission>(Error.Problem(
                "Users.UserPermission.InvalidGrantedBy",
                "Granted by user ID cannot be empty."));

        var userPermission = new UserPermission(userId, permission, grantedBy);

        userPermission.RaiseDomainEvent(new UserPermissionGrantedDomainEvent(
            userId,
            permission.Name,
            permission.Category,
            grantedBy));

        return Result.Success(userPermission);
    }

    public Result Revoke(Guid revokedBy)
    {
        if (revokedBy == Guid.Empty)
            return Result.Failure(Error.Problem(
                "Users.UserPermission.InvalidRevokedBy",
                "Revoked by user ID cannot be empty."));

        if (!IsActive)
            return Result.Failure(Error.Problem(
                "Users.UserPermission.AlreadyRevoked",
                "User permission is already revoked."));

        IsActive = false;
        RevokedAt = DateTime.UtcNow;
        RevokedBy = revokedBy;

        return Result.Success();
    }

    public bool IsValid()
    {
        return IsActive && RevokedAt == null;
    }

    public bool IsValidAt(DateTime dateTime)
    {
        if (!IsActive)
            return false;

        if (GrantedAt > dateTime)
            return false;

        if (RevokedAt.HasValue && RevokedAt.Value <= dateTime)
            return false;

        return true;
    }

    public TimeSpan GetDuration()
    {
        var endDate = RevokedAt ?? DateTime.UtcNow;
        return endDate - GrantedAt;
    }

    public bool CanBeRevoked() => IsActive;

    public bool WasRevokedBy(Guid userId) => RevokedBy == userId;

    public bool WasGrantedBy(Guid userId) => GrantedBy == userId;

    public bool BelongsToCategory(string categoryName) =>
        Permission.BelongsToCategory(categoryName);
}
