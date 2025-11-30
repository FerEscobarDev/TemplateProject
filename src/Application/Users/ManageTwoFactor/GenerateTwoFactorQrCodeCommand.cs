using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ManageTwoFactor;

public sealed record class GenerateTwoFactorQrCodeCommand(Guid UserId) : ICommand<GenerateTwoFactorQrCodeResponse>;
