using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ConfirmEmail;

public sealed record class ConfirmEmailCommand(string Token) : ICommand;

