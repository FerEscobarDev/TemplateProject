using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Roles.Commands;

public sealed record RevokeRoleCommand(
    Guid UserId,
    string RoleName,
    Guid RevokedBy) : ICommand;
