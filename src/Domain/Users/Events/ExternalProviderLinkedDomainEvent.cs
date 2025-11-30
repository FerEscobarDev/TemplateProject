using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

/// <summary>
/// Domain event raised when an external OAuth provider is linked to a user account.
/// </summary>
public sealed record ExternalProviderLinkedDomainEvent(
    Guid ExternalIdentityId,
    Guid UserId,
    string ProviderName,
    string ProviderId,
    string ExternalEmail
) : DomainEvent;
