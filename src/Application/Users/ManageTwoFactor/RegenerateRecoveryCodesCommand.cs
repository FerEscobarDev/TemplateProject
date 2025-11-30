using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ManageTwoFactor;

public sealed record class RegenerateRecoveryCodesCommand(Guid UserId) : ICommand<IEnumerable<string>>;

