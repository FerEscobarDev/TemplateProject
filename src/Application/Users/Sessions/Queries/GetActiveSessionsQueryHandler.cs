using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Sessions.Queries;

internal sealed class GetActiveSessionsQueryHandler(
    IUserRepository userRepository,
    IRefreshTokensRepository refreshTokensRepository) : IQueryHandler<GetActiveSessionsQuery, ActiveSessionsResponse>
{
    public async Task<Result<ActiveSessionsResponse>> Handle(GetActiveSessionsQuery query, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<ActiveSessionsResponse>(UserErrors.NotFound(query.UserId));

        // 2. Get all active sessions for the user
        var activeSessions = await refreshTokensRepository.GetActiveByUserIdAsync(query.UserId, cancellationToken);

        // 3. Create session responses
        var sessionResponses = activeSessions.Select(session => new SessionResponse(
            session.Id,
            session.DeviceInfo.DeviceType,
            session.DeviceInfo.OS,
            session.DeviceInfo.Browser,
            session.DeviceInfo.UserAgent,
            session.SessionMetadata.IPAddress,
            session.SessionMetadata.Location ?? "Unknown Location",
            session.SessionMetadata.CreatedAt,
            session.SessionMetadata.LastActivity,
            IsCurrentSession: query.CurrentSessionId.HasValue && session.Id == query.CurrentSessionId.Value,
            session.GetSessionDuration(),
            session.GetInactivityDuration()
        )).OrderByDescending(s => s.LastActivity).ToList();

        // 4. Create response
        var response = new ActiveSessionsResponse(
            user.Id,
            user.Email.Value,
            user.GetFullName(),
            sessionResponses.Count,
            sessionResponses.AsReadOnly()
        );

        return Result.Success(response);
    }
}
