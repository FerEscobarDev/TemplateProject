using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.Shared;

namespace TemplateProject.Application.Users.RefreshToken;

public sealed record class RefreshTokenCommand(string RefreshToken) : ICommand<AuthenticationResponse>;
