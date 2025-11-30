using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Sessions.Commands;

public sealed record RevokeSessionCommand(
    Guid UserId,
    Guid SessionId,
    string? Reason
) : ICommand;
