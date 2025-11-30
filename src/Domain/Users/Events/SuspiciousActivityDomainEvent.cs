using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

/// <summary>
/// Domain event raised when suspicious activity is detected.
/// This can include: rate limit violations, unusual access patterns, brute force attempts, etc.
/// </summary>
public sealed record SuspiciousActivityDomainEvent(
    Guid? UserId,
    string ActivityType,
    string Description,
    string IPAddress,
    string? UserAgent,
    Dictionary<string, string> Metadata,
    SuspiciousActivitySeverity Severity
) : DomainEvent;

/// <summary>
/// Severity level for suspicious activities
/// </summary>
public enum SuspiciousActivitySeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}
