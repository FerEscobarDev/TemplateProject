using OtpNet;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ManageTwoFactor;

internal sealed class Disable2FaCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork) : ICommandHandler<Disable2FaCommand>
{
    public async Task<Result> Handle(Disable2FaCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.TwoFactorSecretKey))
            return Result.Failure(AuthErrors.TwoFactorNotEnabled());

        var totp = new Totp(Base32Encoding.ToBytes(user.TwoFactorSecretKey));
        if (!totp.VerifyTotp(command.Code, out _, new VerificationWindow(2, 2)))
            return Result.Failure(AuthErrors.InvalidTwoFactorCode());

        var disableResult = user.DisableTwoFactor();
        if (disableResult.IsFailure)
            return disableResult;

        await userRepository.UpdateAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
