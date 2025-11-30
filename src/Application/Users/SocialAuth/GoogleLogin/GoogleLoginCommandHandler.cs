using Microsoft.Extensions.Options;
using TemplateProject.Application.Abstractions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Shared;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.SocialAuth.GoogleLogin;

/// <summary>
/// Handler for Google OAuth login command.
/// Validates the Google ID token, creates or links user account, and returns authentication tokens.
/// </summary>
internal sealed class GoogleLoginCommandHandler(
    IGoogleAuthService googleAuthService,
    IUserRepository userRepository,
    IRefreshTokensRepository refreshTokensRepository,
    ISocialAuthenticationDomainService socialAuthDomainService,
    ICryptographyService cryptographyService,
    IJwtTokenService jwtTokenService,
    IUnitOfWork unitOfWork,
    IOptions<JwtOptions> jwtOptions) : ICommandHandler<GoogleLoginCommand, AuthenticationResponse>
{
    public async Task<Result<AuthenticationResponse>> Handle(
        GoogleLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate Google ID token and extract user information
        var googleUserInfoResult = await googleAuthService.ValidateIdTokenAsync(
            command.GoogleIdToken,
            cancellationToken);

        if (googleUserInfoResult.IsFailure)
            return Result.Failure<AuthenticationResponse>(googleUserInfoResult.Error);

        var googleUserInfo = googleUserInfoResult.Value;

        // 2. Create ExternalProvider value object
        var providerResult = ExternalProvider.CreateGoogle(googleUserInfo.GoogleId);
        if (providerResult.IsFailure)
            return Result.Failure<AuthenticationResponse>(providerResult.Error);

        var provider = providerResult.Value;

        // 3. Check if user exists by email
        var existingUser = await userRepository.GetByEmailOrUsernameAsync(
            googleUserInfo.Email,
            cancellationToken);

        User user;
        ExternalIdentity externalIdentity;

        if (existingUser != null)
        {
            // User exists - link Google provider if not already linked
            user = existingUser;

            // Check if Google provider is already linked
            var existingProvider = user.GetExternalProvider(provider.ProviderName, provider.ProviderId);

            if (existingProvider != null)
            {
                // Provider already linked - just record usage
                existingProvider.RecordUsage();
                externalIdentity = existingProvider;
            }
            else
            {
                // Link new Google provider to existing user
                var externalIdentityResult = ExternalIdentity.Link(
                    user.Id,
                    provider,
                    googleUserInfo.Email,
                    googleUserInfo.FullName);

                if (externalIdentityResult.IsFailure)
                    return Result.Failure<AuthenticationResponse>(externalIdentityResult.Error);

                externalIdentity = externalIdentityResult.Value;

                // Validate provider linking
                var linkValidationResult = socialAuthDomainService.ValidateProviderLinking(user, provider);
                if (linkValidationResult.IsFailure)
                    return Result.Failure<AuthenticationResponse>(linkValidationResult.Error);

                // Link to user entity
                var linkResult = user.LinkExternalProvider(externalIdentity);
                if (linkResult.IsFailure)
                    return Result.Failure<AuthenticationResponse>(linkResult.Error);
            }
        }
        else
        {
            // User does not exist - create new user with Google provider
            var userCreationResult = await socialAuthDomainService.PrepareUserCreationFromOAuth(
                googleUserInfo.Email,
                googleUserInfo.FirstName,
                googleUserInfo.LastName ?? string.Empty,
                provider);

            if (userCreationResult.IsFailure)
                return Result.Failure<AuthenticationResponse>(userCreationResult.Error);

            var (email, personName, userName) = userCreationResult.Value;

            // Create user without password (Google OAuth user)
            // Use a secure random hash as placeholder since password is not used
            var placeholderPasswordHash = cryptographyService.GenerateSecureToken();

            var userResult = User.Create(
                personName.FirstName,
                personName.LastName,
                userName.Value,
                email.Value,
                placeholderPasswordHash);

            if (userResult.IsFailure)
                return Result.Failure<AuthenticationResponse>(userResult.Error);

            user = userResult.Value;

            // Auto-confirm email for Google OAuth users (Google verifies email)
            user.ConfirmEmail();

            // Create external identity
            var externalIdentityResult = ExternalIdentity.Link(
                user.Id,
                provider,
                googleUserInfo.Email,
                googleUserInfo.FullName);

            if (externalIdentityResult.IsFailure)
                return Result.Failure<AuthenticationResponse>(externalIdentityResult.Error);

            externalIdentity = externalIdentityResult.Value;

            // Link to user entity
            var linkResult = user.LinkExternalProvider(externalIdentity);
            if (linkResult.IsFailure)
                return Result.Failure<AuthenticationResponse>(linkResult.Error);

            // Add new user to repository
            await userRepository.AddAsync(user, cancellationToken);
        }

        // 4. Domain events are automatically raised by ExternalIdentity.Link()
        // including ExternalProviderLinkedDomainEvent
        // TODO: Add SocialLoginSuccessfulDomainEvent to ExternalIdentity.RecordUsage() or Link() method

        // 5. Generate JWT access token
        var accessToken = jwtTokenService.GenerateAccessToken(user);

        // 6. Generate and store refresh token
        var refreshTokenValue = cryptographyService.GenerateSecureToken();
        var refreshTokenHash = cryptographyService.Hash(refreshTokenValue);

        // 7. Create device and session info
        var deviceInfo = !string.IsNullOrWhiteSpace(command.DeviceType)
            ? DeviceInfo.Create(
                command.DeviceType,
                command.OperatingSystem ?? "Unknown",
                command.Browser ?? "Unknown",
                command.UserAgent ?? "Unknown").Value
            : DeviceInfo.CreateUnknown();

        var sessionMetadata = SessionMetadata.CreateNew(command.IpAddress ?? "0.0.0.0");

        var refreshToken = Domain.RefreshTokens.RefreshToken.Create(
            refreshTokenHash,
            DateTime.UtcNow.AddDays(jwtOptions.Value.RefreshTokenExpirationDays),
            user.Id,
            deviceInfo,
            sessionMetadata);

        await refreshTokensRepository.AddAsync(refreshToken, cancellationToken);

        // 8. Save changes to database
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 9. Return authentication response
        return new AuthenticationResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            ExpiresIn = jwtTokenService.GetExpirationSeconds()
        };
    }
}
