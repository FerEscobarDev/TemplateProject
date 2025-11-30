namespace TemplateProject.Application.Users.Roles.Queries;

public sealed record UserRolesResponse(
    Guid UserId,
    string UserEmail,
    string UserFullName,
    IReadOnlyList<UserRoleDto> Roles);

public sealed record UserRoleDto(
    Guid Id,
    string RoleName,
    string RoleDescription,
    bool IsSystemRole,
    bool IsActive,
    DateTime AssignedAt,
    string AssignedByName,
    DateTime? RevokedAt,
    string? RevokedByName);
