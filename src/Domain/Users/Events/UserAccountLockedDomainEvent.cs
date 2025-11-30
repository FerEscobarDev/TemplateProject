using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

/// <summary>
/// Domain event raised when a user account is locked due to security policy violations
/// (e.g., too many failed login attempts, suspicious activity).
/// </summary>
public sealed record UserAccountLockedDomainEvent(
    Guid UserId,
    string Email,
    string UserName,
    string Reason,
    string IPAddress,
    DateTime LockedUntil,
    int FailedAttempts
) : DomainEvent;
