using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Entities;

public sealed class UserRole : Entity
{
    private UserRole() { } // Constructor privado para EF Core

    private UserRole(Guid userId, Role role, Guid assignedBy)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Role = role;
        AssignedBy = assignedBy;
        AssignedAt = DateTime.UtcNow;
        IsActive = true;
    }

    public Guid UserId { get; private set; }
    public Role Role { get; private set; } = default!;
    public Guid AssignedBy { get; private set; }
    public DateTime AssignedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public Guid? RevokedBy { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<UserRole> Assign(Guid userId, Role role, Guid assignedBy)
    {
        if (userId == Guid.Empty)
            return Result.Failure<UserRole>(UserErrors.UserRole.InvalidUserId());

        if (role == null)
            return Result.Failure<UserRole>(UserErrors.UserRole.RoleRequired());

        if (assignedBy == Guid.Empty)
            return Result.Failure<UserRole>(UserErrors.UserRole.InvalidAssignedBy());

        var userRole = new UserRole(userId, role, assignedBy);

        userRole.RaiseDomainEvent(new UserRoleAssignedDomainEvent(
            userRole.Id,
            userId,
            role.Name,
            assignedBy));

        return Result.Success(userRole);
    }

    public Result Revoke(Guid revokedBy)
    {
        if (revokedBy == Guid.Empty)
            return Result.Failure(UserErrors.UserRole.InvalidRevokedBy());

        if (!IsActive)
            return Result.Failure(UserErrors.UserRole.AlreadyRevoked());

        if (Role.IsSystemRole)
            return Result.Failure(UserErrors.UserRole.CannotRevokeSystemRole());

        IsActive = false;
        RevokedAt = DateTime.UtcNow;
        RevokedBy = revokedBy;

        RaiseDomainEvent(new UserRoleRevokedDomainEvent(
            Id,
            UserId,
            Role.Name,
            revokedBy));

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

        if (AssignedAt > dateTime)
            return false;

        if (RevokedAt.HasValue && RevokedAt.Value <= dateTime)
            return false;

        return true;
    }

    public TimeSpan GetDuration()
    {
        var endDate = RevokedAt ?? DateTime.UtcNow;
        return endDate - AssignedAt;
    }

    public bool CanBeRevoked() => IsActive && !Role.IsSystemRole;

    public bool WasRevokedBy(Guid userId) => RevokedBy == userId;

    public bool WasAssignedBy(Guid userId) => AssignedBy == userId;
}
