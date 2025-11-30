using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ManageTwoFactor;

internal sealed class GenerateTwoFactorQrCodeCommandHandler(
    IUserRepository userRepository, 
    ITwoFactorService twoFactorService,
    IUnitOfWork unitOfWork) : ICommandHandler<GenerateTwoFactorQrCodeCommand, GenerateTwoFactorQrCodeResponse>
{
    public async Task<Result<GenerateTwoFactorQrCodeResponse>> Handle(GenerateTwoFactorQrCodeCommand regenerateRecoveriCodesCommand,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(regenerateRecoveriCodesCommand.UserId, cancellationToken);
        if (user is null)
            return Result.Failure<GenerateTwoFactorQrCodeResponse>(AuthErrors.InvalidToken());

        if (!string.IsNullOrWhiteSpace(user.TwoFactorSecretKey))
            return new GenerateTwoFactorQrCodeResponse(user.TwoFactorSecretKey, twoFactorService.GenerateQrCodeUri(user.Email.Value, user.TwoFactorSecretKey));

        var secret = twoFactorService.GenerateSecretKey();
        var generateResult = user.GenerateTwoFactorSecret(secret);
        if (generateResult.IsFailure)
            return Result.Failure<GenerateTwoFactorQrCodeResponse>(generateResult.Error);

        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var uri = twoFactorService.GenerateQrCodeUri(user.Email.Value, secret);
        return new GenerateTwoFactorQrCodeResponse(secret, uri);
    }
}
