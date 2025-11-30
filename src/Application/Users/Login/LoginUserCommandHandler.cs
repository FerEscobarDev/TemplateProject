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
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.Events;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Login;

internal sealed class LoginUserCommandHandler(
    IUserRepository userRepository,
    ICryptographyService cryptographyService,
    IJwtTokenService jwtTokenService,
    IRefreshTokensRepository refreshTokensRepository,
    IRateLimitingService rateLimitingService,
    IAuthenticationDomainService authenticationDomainService,
    IUnitOfWork unitOfWork,
    IOptions<JwtOptions> jwtOptions) : ICommandHandler<LoginUserCommand, AuthenticationResponse>
{
    public async Task<Result<AuthenticationResponse>> Handle(LoginUserCommand command, CancellationToken cancellationToken = default)
    {
        // 0. Check for account lockout due to failed attempts
        var isLockedOut = await rateLimitingService.IsLockedOutAsync(command.EmailOrUsername, cancellationToken);
        if (isLockedOut)
        {
            var lockoutExpiration = await rateLimitingService.GetLockoutExpirationAsync(command.EmailOrUsername, cancellationToken);
            var remainingMinutes = lockoutExpiration.HasValue
                ? (int)(lockoutExpiration.Value - DateTime.UtcNow).TotalMinutes
                : 5;

            return Result.Failure<AuthenticationResponse>(
                AuthErrors.AccountLockedOut(remainingMinutes));
        }

        // 1. Get user by email or username
        var user = await userRepository.GetByEmailOrUsernameAsync(command.EmailOrUsername, cancellationToken);
        if (user is null)
        {
            // Record failed attempt for brute force protection
            await RecordFailedLoginAttemptAsync(command.EmailOrUsername, null, cancellationToken);
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidCredentials());
        }

        // 2. Validate user can login (business rule)
        if (!user.CanLogin())
        {
            await RecordFailedLoginAttemptAsync(command.EmailOrUsername, user, cancellationToken);
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidCredentials());
        }

        // 3. Verify password using cryptography service
        if (!cryptographyService.VerifyPassword(user, user.PasswordHash, command.Password))
        {
            await RecordFailedLoginAttemptAsync(command.EmailOrUsername, user, cancellationToken);
            return Result.Failure<AuthenticationResponse>(AuthErrors.InvalidCredentials());
        }

        // 4. Handle Two-Factor Authentication if enabled
        if (user.TwoFactorEnabled)
        {
            if (string.IsNullOrWhiteSpace(command.TwoFactorCode) && string.IsNullOrWhiteSpace(command.RecoveryCode))
                return Result.Failure<AuthenticationResponse>(AuthErrors.TwoAuthenticationRequired());

            var twoFactorResult = authenticationDomainService.ValidateTwoFactorAuthentication(
                user, command.TwoFactorCode, command.RecoveryCode);

            if (twoFactorResult.IsFailure)
                return Result.Failure<AuthenticationResponse>(twoFactorResult.Error);

            // If recovery code was used, update the user's recovery codes
            if (!string.IsNullOrWhiteSpace(command.RecoveryCode))
            {
                var useRecoveryResult = user.UseRecoveryCodeSafely(command.RecoveryCode, authenticationDomainService);
                if (useRecoveryResult.IsFailure)
                    return Result.Failure<AuthenticationResponse>(useRecoveryResult.Error);

                await userRepository.UpdateAsync(user, cancellationToken);
            }
        }

        // 5. Generate JWT access token
        var accessToken = jwtTokenService.GenerateAccessToken(user);

        // 6. Generate and store refresh token
        var refreshTokenValue = cryptographyService.GenerateSecureToken();
        var refreshTokenHash = cryptographyService.Hash(refreshTokenValue);
        
        // 7. Create device and session info
        var deviceInfo = DeviceInfo.CreateUnknown(); // TODO: Extract from request in future
        var sessionMetadata = SessionMetadata.CreateNew("0.0.0.0"); // TODO: Extract from request in future
        
        var refreshToken = Domain.RefreshTokens.RefreshToken.Create(
            refreshTokenHash,
            DateTime.UtcNow.AddDays(jwtOptions.Value.RefreshTokenExpirationDays),
            user.Id,
            deviceInfo,
            sessionMetadata);

        await refreshTokensRepository.AddAsync(refreshToken, cancellationToken);

        // 8. Reset failed attempts on successful login
        await rateLimitingService.ResetFailedAttemptsAsync(command.EmailOrUsername, cancellationToken);

        // 9. Save changes to database
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 10. Return authentication response
        return new AuthenticationResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            ExpiresIn = jwtTokenService.GetExpirationSeconds()
        };
    }

    private async Task RecordFailedLoginAttemptAsync(
        string identifier,
        User? user,
        CancellationToken cancellationToken)
    {
        var failedAttempts = await rateLimitingService.RecordFailedAttemptAsync(identifier, cancellationToken);

        // Check if the user is now locked out
        var isLockedOut = await rateLimitingService.IsLockedOutAsync(identifier, cancellationToken);
        if (isLockedOut && user != null)
        {
            var lockoutExpiration = await rateLimitingService.GetLockoutExpirationAsync(identifier, cancellationToken);

            // Record account lockout via User entity to raise domain event
            user.RecordAccountLockout(
                "Too many failed login attempts",
                "0.0.0.0", // TODO: Extract from request context in future
                lockoutExpiration ?? DateTime.UtcNow.AddMinutes(5),
                failedAttempts
            );
        }
    }
}
