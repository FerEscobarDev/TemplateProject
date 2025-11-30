using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.Sessions.Commands;
using TemplateProject.Application.Users.Sessions.Queries;
using TemplateProjectApi.Common.Extensions;
using TemplateProjectApi.Infrastructure;

namespace TemplateProjectApi.Controllers.Users;

[ApiController]
[Route("api/users/sessions")]
[Authorize]
public class SessionsController(
    ICommandHandler<RevokeSessionCommand> revokeSessionHandler,
    ICommandHandler<RevokeAllSessionsCommand> revokeAllSessionsHandler,
    IQueryHandler<GetActiveSessionsQuery, ActiveSessionsResponse> getActiveSessionsHandler,
    IQueryHandler<GetSessionHistoryQuery, SessionHistoryResponse> getSessionHistoryHandler)
    : ControllerBase
{
    [HttpPost("revoke")]
    public async Task<IResult> RevokeSession([FromBody] RevokeSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await revokeSessionHandler.Handle(command, cancellationToken);
        return result.Match(Results.NoContent, CustomResult.Problem);
    }

    [HttpPost("revoke-all")]
    public async Task<IResult> RevokeAllSessions([FromBody] RevokeAllSessionsCommand command, CancellationToken cancellationToken)
    {
        var result = await revokeAllSessionsHandler.Handle(command, cancellationToken);
        return result.Match(Results.NoContent, CustomResult.Problem);
    }

    [HttpGet("{userId:guid}/active")]
    public async Task<IResult> GetActiveSessions(Guid userId, [FromQuery] Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var query = new GetActiveSessionsQuery(userId, currentSessionId);
        var result = await getActiveSessionsHandler.Handle(query, cancellationToken);
        return result.Match(Results.Ok, CustomResult.Problem);
    }

    [HttpGet("{userId:guid}/history")]
    public async Task<IResult> GetSessionHistory(Guid userId, CancellationToken cancellationToken)
    {
        var query = new GetSessionHistoryQuery(userId);
        var result = await getSessionHistoryHandler.Handle(query, cancellationToken);
        return result.Match(Results.Ok, CustomResult.Problem);
    }
}
