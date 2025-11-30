namespace TemplateProject.Application.Users.Roles.Queries;

public sealed record RolePermissionsResponse(
    Guid UserId,
    string UserEmail,
    string UserFullName,
    IReadOnlyList<string> ActiveRoles,
    IReadOnlyList<UserPermissionDto> DirectPermissions,
    IReadOnlyList<string> AllEffectivePermissions);

public sealed record UserPermissionDto(
    Guid Id,
    string PermissionName,
    string PermissionCategory,
    string PermissionDescription,
    string FullPermissionName,
    bool IsActive,
    DateTime GrantedAt,
    string GrantedByName,
    DateTime? RevokedAt,
    string? RevokedByName);
