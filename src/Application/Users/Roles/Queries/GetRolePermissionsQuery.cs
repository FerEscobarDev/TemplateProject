using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Roles.Queries;

public sealed record GetRolePermissionsQuery(Guid UserId) : IQuery<RolePermissionsResponse>;
