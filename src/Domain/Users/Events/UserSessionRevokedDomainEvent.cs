using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserSessionRevokedDomainEvent(
    Guid UserId,
    Guid SessionId,
    string DeviceInfo,
    string IPAddress,
    string? Reason,
    bool WasCurrentSession
) : DomainEvent;
