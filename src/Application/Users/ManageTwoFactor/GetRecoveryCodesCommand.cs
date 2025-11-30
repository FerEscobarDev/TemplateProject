using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.ManageTwoFactor;

public sealed record class GetRecoveryCodesCommand(Guid UserId) : ICommand<IEnumerable<string>>;
