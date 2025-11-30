using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserRoleAssignedDomainEvent(
    Guid UserRoleId,
    Guid UserId,
    string RoleName,
    Guid AssignedBy) : DomainEvent;
