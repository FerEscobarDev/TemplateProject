using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.GetUserAuthenticate;

public sealed record class GetUserAuthenticateByIdQuery(Guid UserId) : IQuery<UserResponse>;
