using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Roles.Commands;

public sealed record AssignRoleCommand(
    Guid UserId,
    string RoleName,
    string RoleDescription,
    bool IsSystemRole,
    Guid AssignedBy) : ICommand;
