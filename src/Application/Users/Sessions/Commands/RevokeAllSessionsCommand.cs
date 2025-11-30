using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Sessions.Commands;

public sealed record RevokeAllSessionsCommand(
    Guid UserId,
    Guid? ExceptSessionId,
    string? Reason
) : ICommand;
