using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

/// <summary>
/// Domain event raised when an external OAuth provider is unlinked from a user account.
/// </summary>
public sealed record ExternalProviderUnlinkedDomainEvent(
    Guid ExternalIdentityId,
    Guid UserId,
    string ProviderName,
    string ProviderId
) : DomainEvent;
