using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;
using System.Text.Json;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;

namespace TemplateProject.Application.Users.ManageTwoFactor;

internal sealed class RegenerateRecoveryCodesCommandHandler(
        IUserRepository userRepository,
        ITwoFactorService twoFactorService,
        IUnitOfWork unitOfWork) : ICommandHandler<RegenerateRecoveryCodesCommand, IEnumerable<string>>
{
    public async Task<Result<IEnumerable<string>>> Handle(RegenerateRecoveryCodesCommand regenerateRecoveriCodesCommand, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(regenerateRecoveriCodesCommand.UserId, cancellationToken);
        if (user is null || !user.TwoFactorEnabled)
            return Result.Failure<IEnumerable<string>>(AuthErrors.TwoFactorNotEnabled());

        var recoveryCodes = twoFactorService.GenerateRecoveryCodes(10);
        var serializedCodes = JsonSerializer.Serialize(recoveryCodes);
        var regenerateResult = user.RegenerateRecoveryCodes(serializedCodes);
        if (regenerateResult.IsFailure)
            return Result.Failure<IEnumerable<string>>(regenerateResult.Error);

        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return recoveryCodes;
    }
}
