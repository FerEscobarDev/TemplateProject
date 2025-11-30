using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ForgotPassword;

public sealed record class ForgotPasswordCommand(string Email) : ICommand;
