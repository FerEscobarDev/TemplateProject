using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Sessions.Queries;

internal sealed class GetSessionHistoryQueryHandler(
    IUserRepository userRepository,
    IRefreshTokensRepository refreshTokensRepository) : IQueryHandler<GetSessionHistoryQuery, SessionHistoryResponse>
{
    public async Task<Result<SessionHistoryResponse>> Handle(GetSessionHistoryQuery query, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<SessionHistoryResponse>(UserErrors.NotFound(query.UserId));

        // 2. Get sessions based on filters
        var sessions = await refreshTokensRepository.GetByUserIdAsync(query.UserId, cancellationToken);

        // 3. Apply filters
        var filteredSessions = sessions.AsEnumerable();

        if (!query.IncludeActive)
        {
            filteredSessions = filteredSessions.Where(s => !s.IsActive());
        }

        if (!query.IncludeRevoked)
        {
            filteredSessions = filteredSessions.Where(s => !s.Revoked);
        }

        // 4. Apply pagination
        var totalSessions = filteredSessions.Count();
        var paginatedSessions = filteredSessions
            .OrderByDescending(s => s.CreatedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        // 5. Create session history items
        var sessionHistoryItems = paginatedSessions.Select(session => new SessionHistoryItem(
            session.Id,
            session.DeviceInfo.DeviceType,
            session.DeviceInfo.OS,
            session.DeviceInfo.Browser,
            session.DeviceInfo.UserAgent,
            session.SessionMetadata.IPAddress,
            session.SessionMetadata.Location ?? "Unknown Location",
            session.SessionMetadata.CreatedAt,
            session.SessionMetadata.LastActivity,
            session.IsActive(),
            session.Revoked,
            session.RevokedAt,
            session.RevokedReason,
            session.Revoked || session.IsExpired() ? session.GetSessionDuration() : null
        )).ToList();

        // 6. Create response
        var response = new SessionHistoryResponse(
            user.Id,
            user.Email.Value,
            user.GetFullName(),
            totalSessions,
            sessionHistoryItems.AsReadOnly()
        );

        return Result.Success(response);
    }
}
