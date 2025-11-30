using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;

/// <summary>
/// Handler for unlinking an external OAuth provider from a user account.
/// </summary>
internal sealed class UnlinkExternalProviderCommandHandler(
    IUserRepository userRepository,
    ISocialAuthenticationDomainService socialAuthDomainService,
    IUnitOfWork unitOfWork) : ICommandHandler<UnlinkExternalProviderCommand>
{
    public async Task<Result> Handle(
        UnlinkExternalProviderCommand command,
        CancellationToken cancellationToken = default)
    {
        // 1. Get user by ID
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user == null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Create ExternalProvider value object
        var providerResult = ExternalProvider.Create(
            command.ProviderName,
            command.ProviderId);

        if (providerResult.IsFailure)
            return Result.Failure(providerResult.Error);

        var provider = providerResult.Value;

        // 3. Check if provider is linked
        var externalIdentity = user.GetExternalProvider(provider.ProviderName, provider.ProviderId);
        if (externalIdentity == null)
            return Result.Failure(UserErrors.ExternalIdentity.NotLinked());

        // 4. Validate that user can unlink this provider
        // User must have either a password or at least 2 external providers
        var hasPassword = user.HasPassword();
        var otherProvidersCount = user.GetActiveExternalProviders()
            .Count(ep => !ep.Provider.Equals(provider));

        var unlinkValidationResult = socialAuthDomainService.ValidateProviderUnlinking(
            user,
            hasPassword,
            otherProvidersCount);

        if (unlinkValidationResult.IsFailure)
            return Result.Failure(unlinkValidationResult.Error);

        // 5. Unlink provider from user (raises ExternalProviderUnlinkedDomainEvent)
        var unlinkResult = user.UnlinkExternalProvider(provider);
        if (unlinkResult.IsFailure)
            return Result.Failure(unlinkResult.Error);

        // 6. Save changes
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
