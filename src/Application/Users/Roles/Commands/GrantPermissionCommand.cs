using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Roles.Commands;

public sealed record GrantPermissionCommand(
    Guid UserId,
    string PermissionName,
    string PermissionCategory,
    string PermissionDescription,
    Guid GrantedBy) : ICommand;
