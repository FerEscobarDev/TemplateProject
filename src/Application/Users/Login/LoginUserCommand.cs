using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.Shared;

namespace TemplateProject.Application.Users.Login
{
    public sealed record class LoginUserCommand(
        string EmailOrUsername,
        string Password,
        string? TwoFactorCode,
        string? RecoveryCode) : ICommand<AuthenticationResponse>;
}
