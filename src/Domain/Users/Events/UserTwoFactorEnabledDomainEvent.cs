using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserTwoFactorEnabledDomainEvent(
    Guid UserId,
    string Email
) : DomainEvent;
