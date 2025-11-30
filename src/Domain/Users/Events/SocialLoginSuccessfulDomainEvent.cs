using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

/// <summary>
/// Domain event raised when a user successfully authenticates using a social OAuth provider.
/// </summary>
public sealed record SocialLoginSuccessfulDomainEvent(
    Guid UserId,
    string ProviderName,
    string ProviderId,
    string ExternalEmail,
    string IPAddress,
    string DeviceInfo,
    bool IsNewAccount
) : DomainEvent;
