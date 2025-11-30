using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.Logout
{
    public sealed record class LogoutCommand(string RefreshToken) : ICommand;
}
