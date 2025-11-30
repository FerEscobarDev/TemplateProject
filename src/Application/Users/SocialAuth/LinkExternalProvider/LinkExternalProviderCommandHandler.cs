using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;

/// <summary>
/// Handler for linking an external OAuth provider to an existing user account.
/// </summary>
internal sealed class LinkExternalProviderCommandHandler(
    IGoogleAuthService googleAuthService,
    IUserRepository userRepository,
    ISocialAuthenticationDomainService socialAuthDomainService,
    IUnitOfWork unitOfWork) : ICommandHandler<LinkExternalProviderCommand>
{
    public async Task<Result> Handle(
        LinkExternalProviderCommand command,
        CancellationToken cancellationToken = default)
    {
        // 1. Get user by ID
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user == null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Validate and create external provider based on provider name
        ExternalProvider provider;
        string externalEmail;
        string? externalName;

        if (command.ProviderName.Equals("google", StringComparison.OrdinalIgnoreCase))
        {
            // Validate Google ID token
            if (string.IsNullOrWhiteSpace(command.GoogleIdToken))
            {
                return Result.Failure(Error.Validation(
                    "SocialAuth.TokenRequired",
                    "Google ID token is required for Google provider."));
            }

            var googleUserInfoResult = await googleAuthService.ValidateIdTokenAsync(
                command.GoogleIdToken,
                cancellationToken);

            if (googleUserInfoResult.IsFailure)
                return Result.Failure(googleUserInfoResult.Error);

            var googleUserInfo = googleUserInfoResult.Value;

            var providerResult = ExternalProvider.CreateGoogle(googleUserInfo.GoogleId);
            if (providerResult.IsFailure)
                return Result.Failure(providerResult.Error);

            provider = providerResult.Value;
            externalEmail = googleUserInfo.Email;
            externalName = googleUserInfo.FullName;

            // Validate social login attempt (email consistency check)
            var validationResult = socialAuthDomainService.ValidateSocialLoginAttempt(
                provider,
                externalEmail,
                user.Email);

            if (validationResult.IsFailure)
                return Result.Failure(validationResult.Error);
        }
        else
        {
            return Result.Failure(Error.Validation(
                "SocialAuth.UnsupportedProvider",
                $"Provider '{command.ProviderName}' is not yet supported."));
        }

        // 3. Validate provider linking business rules
        var linkValidationResult = socialAuthDomainService.ValidateProviderLinking(user, provider);
        if (linkValidationResult.IsFailure)
            return Result.Failure(linkValidationResult.Error);

        // 4. Check if provider is already linked
        var existingProvider = user.GetExternalProvider(provider.ProviderName, provider.ProviderId);
        if (existingProvider != null)
            return Result.Failure(UserErrors.ExternalIdentity.AlreadyLinked());

        // 5. Create external identity entity
        var externalIdentityResult = ExternalIdentity.Link(
            user.Id,
            provider,
            externalEmail,
            externalName);

        if (externalIdentityResult.IsFailure)
            return Result.Failure(externalIdentityResult.Error);

        var externalIdentity = externalIdentityResult.Value;

        // 6. Link to user entity (raises ExternalProviderLinkedDomainEvent)
        var linkResult = user.LinkExternalProvider(externalIdentity);
        if (linkResult.IsFailure)
            return Result.Failure(linkResult.Error);

        // 7. Save changes
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
