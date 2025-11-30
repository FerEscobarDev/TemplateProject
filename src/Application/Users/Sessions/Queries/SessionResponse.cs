namespace TemplateProject.Application.Users.Sessions.Queries;

public sealed record SessionResponse(
    Guid SessionId,
    string DeviceType,
    string OS,
    string Browser,
    string UserAgent,
    string IPAddress,
    string Location,
    DateTime CreatedAt,
    DateTime LastActivity,
    bool IsCurrentSession,
    TimeSpan SessionDuration,
    TimeSpan InactivityDuration
);

public sealed record ActiveSessionsResponse(
    Guid UserId,
    string UserEmail,
    string UserName,
    int TotalActiveSessions,
    IReadOnlyList<SessionResponse> Sessions
);

public sealed record SessionHistoryResponse(
    Guid UserId,
    string UserEmail,
    string UserName,
    int TotalSessions,
    IReadOnlyList<SessionHistoryItem> Sessions
);

public sealed record SessionHistoryItem(
    Guid SessionId,
    string DeviceType,
    string OS,
    string Browser,
    string UserAgent,
    string IPAddress,
    string Location,
    DateTime CreatedAt,
    DateTime? LastActivity,
    bool IsActive,
    bool WasRevoked,
    DateTime? RevokedAt,
    string? RevokedReason,
    TimeSpan? SessionDuration
);
