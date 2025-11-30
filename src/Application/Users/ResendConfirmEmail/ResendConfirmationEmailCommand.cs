using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ResendConfirmEmail;

public sealed record class ResendConfirmationEmailCommand(string Email) : ICommand;
