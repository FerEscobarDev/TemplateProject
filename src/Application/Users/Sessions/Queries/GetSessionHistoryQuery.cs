using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Sessions.Queries;

public sealed record GetSessionHistoryQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 20,
    bool IncludeActive = true,
    bool IncludeRevoked = true
) : IQuery<SessionHistoryResponse>;
