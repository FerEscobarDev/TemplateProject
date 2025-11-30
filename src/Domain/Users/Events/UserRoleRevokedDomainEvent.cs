using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserRoleRevokedDomainEvent(
    Guid UserRoleId,
    Guid UserId,
    string RoleName,
    Guid RevokedBy) : DomainEvent;
