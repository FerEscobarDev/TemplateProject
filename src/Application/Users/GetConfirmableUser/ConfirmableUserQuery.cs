using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.GetConfirmableUser;

public sealed record class ConfirmableUserQuery(
    string EmailOrUserName
) : IQuery<ConfirmableUserResponse>;
