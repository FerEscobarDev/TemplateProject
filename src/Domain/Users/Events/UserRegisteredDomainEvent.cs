using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserRegisteredDomainEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName
) : DomainEvent;
