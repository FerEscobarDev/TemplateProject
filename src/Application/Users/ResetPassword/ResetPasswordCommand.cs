using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ResetPassword;

public sealed record class ResetPasswordCommand(string Token, string NewPassword, string ConfirmPassword) : ICommand;
