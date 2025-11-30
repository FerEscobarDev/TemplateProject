using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;
using System.Text.Json;
using TemplateProject.Application.Abstractions.Repository;

namespace TemplateProject.Application.Users.ManageTwoFactor;

internal sealed class GetRecoveryCodesCommandHandler(IUserRepository userRepository) : ICommandHandler<GetRecoveryCodesCommand, IEnumerable<string>>
{
    public async Task<Result<IEnumerable<string>>> Handle(GetRecoveryCodesCommand regenerateRecoveriCodesCommand, CancellationToken cancellationToken)
    {
        //TODO: Consumir contexto directamente y obtener unicamente los datos necesarios
        var user = await userRepository.GetByIdAsync(regenerateRecoveriCodesCommand.UserId, cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.TwoFactorRecoveryCodes))
            return Result.Failure<IEnumerable<string>>(AuthErrors.RecoveryCodesNotFound());

        return JsonSerializer.Deserialize<List<string>>(user.TwoFactorRecoveryCodes!)!;
    }
}
