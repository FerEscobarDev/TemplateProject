using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record SuspiciousLoginDetectedDomainEvent(
    Guid UserId,
    Guid SessionId,
    string DeviceInfo,
    string IPAddress,
    string Location,
    string SuspiciousActivity,
    string SecurityRecommendation,
    DateTime DetectedAt
) : DomainEvent;
