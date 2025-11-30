using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Roles.Queries;

public sealed record GetUserRolesQuery(Guid UserId) : IQuery<UserRolesResponse>;
