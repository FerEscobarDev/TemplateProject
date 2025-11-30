using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserEmailConfirmedDomainEvent(
    Guid UserId,
    string Email
) : DomainEvent;
