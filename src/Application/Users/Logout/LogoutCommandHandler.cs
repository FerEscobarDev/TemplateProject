using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Logout;

internal sealed class LogoutCommandHandler(
    ICryptographyService cryptographyService,
    IRefreshTokensRepository refreshTokensRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Hash the refresh token for lookup
        var refreshTokenHash = cryptographyService.Hash(command.RefreshToken);

        // 2. Get the stored refresh token
        var storedToken = await refreshTokensRepository.GetValidByHashAsync(refreshTokenHash, cancellationToken);

        if (storedToken is null)
            return Result.Failure(AuthErrors.InvalidToken());

        // 3. Revoke the refresh token
        storedToken.Revoke("User logout");

        // 4. Save changes to database
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success();
    }
}
