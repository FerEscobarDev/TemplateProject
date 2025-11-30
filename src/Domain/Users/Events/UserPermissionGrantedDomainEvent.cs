using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Events;

public sealed record UserPermissionGrantedDomainEvent(
    Guid UserId,
    string PermissionName,
    string PermissionCategory,
    Guid GrantedBy) : DomainEvent;
