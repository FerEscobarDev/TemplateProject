using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Sessions.Queries;

public sealed record GetActiveSessionsQuery(
    Guid UserId,
    Guid? CurrentSessionId
) : IQuery<ActiveSessionsResponse>;
