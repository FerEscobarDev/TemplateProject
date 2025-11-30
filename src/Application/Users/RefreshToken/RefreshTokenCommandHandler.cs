using Microsoft.Extensions.Options;
using TemplateProject.Application.Abstractions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Shared;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.RefreshToken;

public sealed class RefreshTokenCommandHandler(
    ICryptographyService cryptographyService,
    IJwtTokenService jwtTokenService,
    IRefreshTokensRepository refreshTokensRepository,
    IUnitOfWork unitOfWork,
    IOptions<JwtOptions> jwtOptions) : ICommandHandler<RefreshTokenCommand, AuthenticationResponse>
{
    public async Task<Result<AuthenticationResponse>> Handle(RefreshTokenCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Hash the provided refresh token for lookup
        var refreshTokenHash = cryptographyService.Hash(command.RefreshToken);

        // 2. Get the stored refresh token with user data
        var storedToken = await refreshTokensRepository.GetValidTokenWithUserAsync(refreshTokenHash, cancellationToken);

        if (storedToken is null)
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidToken());

        // 3. Validate token can be refreshed (checks expiration and revocation)
        if (!storedToken.CanBeRefreshed())
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidToken());

        // 5. Validate user can still login (business rule)
        var user = storedToken.User;
        if (!user.CanLogin())
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidCredentials());

        // 6. Revoke the old refresh token (one-time use)
        storedToken.Revoke("Token refreshed");

        // 7. Generate new JWT access token
        var newAccessToken = jwtTokenService.GenerateAccessToken(user);

        // 8. Generate new refresh token
        var newRefreshTokenValue = cryptographyService.GenerateSecureToken();
        var newRefreshTokenHash = cryptographyService.Hash(newRefreshTokenValue);

        // 9. Create device and session info for new token
        var deviceInfo = DeviceInfo.CreateUnknown(); // TODO: Extract from request in future
        var sessionMetadata = SessionMetadata.CreateNew("0.0.0.0"); // TODO: Extract from request in future

        // 10. Create and store new refresh token using factory method
        var newStoredToken = Domain.RefreshTokens.RefreshToken.Create(
            newRefreshTokenHash,
            DateTime.UtcNow.AddDays(jwtOptions.Value.RefreshTokenExpirationDays),
            user.Id,
            deviceInfo,
            sessionMetadata);

        await refreshTokensRepository.AddAsync(newStoredToken, cancellationToken);

        // 11. Save all changes
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 12. Return new authentication response
        return new AuthenticationResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshTokenValue,
            ExpiresIn = jwtTokenService.GetExpirationSeconds()
        };
    }
}
