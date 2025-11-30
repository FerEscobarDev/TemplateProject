using OtpNet;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;
using System.Text.Json;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;

namespace TemplateProject.Application.Users.ManageTwoFactor;

internal sealed class Enable2FaCommandHandler(
    IUserRepository userRepository, 
    ITwoFactorService twoFactorService,
    IUnitOfWork unitOfWork) : ICommandHandler<Enable2FaCommand>
{
    public async Task<Result> Handle(Enable2FaCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(AuthErrors.InvalidToken());

        if (string.IsNullOrWhiteSpace(user.TwoFactorSecretKey))
            return Result.Failure(AuthErrors.TwoFactorNotEnabled());

        var totp = new Totp(Base32Encoding.ToBytes(user.TwoFactorSecretKey));

        if (!totp.VerifyTotp(command.Code, out _, new VerificationWindow(2, 2)))
            return Result.Failure(AuthErrors.InvalidTwoFactorCode());

        var recoveryCodes = JsonSerializer.Serialize(twoFactorService.GenerateRecoveryCodes(8));
        var enableResult = user.EnableTwoFactor(user.TwoFactorSecretKey, recoveryCodes);
        if (enableResult.IsFailure)
            return enableResult;

        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
