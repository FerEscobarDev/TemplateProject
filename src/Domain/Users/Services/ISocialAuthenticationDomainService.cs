using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

/// <summary>
/// Domain service interface for handling social authentication business logic and validations.
/// </summary>
public interface ISocialAuthenticationDomainService
{
    /// <summary>
    /// Validates OAuth claims received from an external provider.
    /// </summary>
    /// <param name="providerName">The name of the OAuth provider (e.g., "google").</param>
    /// <param name="providerId">The external user ID from the provider.</param>
    /// <param name="email">The email address from the provider.</param>
    /// <param name="name">The name from the provider (optional).</param>
    /// <returns>A Result containing the validated ExternalProvider or an error.</returns>
    Result<ExternalProvider> ValidateOAuthClaims(
        string? providerName,
        string? providerId,
        string? email,
        string? name = null);

    /// <summary>
    /// Creates a new user from OAuth provider information.
    /// This method validates that the user doesn't already exist and generates appropriate credentials.
    /// </summary>
    /// <param name="email">The email from the OAuth provider.</param>
    /// <param name="firstName">The first name from the OAuth provider.</param>
    /// <param name="lastName">The last name from the OAuth provider (optional).</param>
    /// <param name="provider">The external provider information.</param>
    /// <returns>A Result containing a tuple of (Email, PersonName, UserName) or an error.</returns>
    Task<Result<(Email Email, PersonName PersonName, UserName UserName)>> PrepareUserCreationFromOAuth(
        string email,
        string firstName,
        string? lastName,
        ExternalProvider provider);

    /// <summary>
    /// Validates that a user can link an external provider.
    /// </summary>
    /// <param name="user">The user attempting to link the provider.</param>
    /// <param name="provider">The external provider to link.</param>
    /// <returns>A Result indicating success or failure.</returns>
    Result ValidateProviderLinking(User user, ExternalProvider provider);

    /// <summary>
    /// Validates that a social login attempt is legitimate and secure.
    /// </summary>
    /// <param name="provider">The external provider being used.</param>
    /// <param name="externalEmail">The email from the external provider.</param>
    /// <param name="internalEmail">The email of the internal user account.</param>
    /// <returns>A Result indicating success or failure.</returns>
    Result ValidateSocialLoginAttempt(
        ExternalProvider provider,
        string externalEmail,
        Email internalEmail);

    /// <summary>
    /// Validates that a user can unlink an external provider.
    /// Ensures the user has at least one way to authenticate after unlinking.
    /// </summary>
    /// <param name="user">The user attempting to unlink the provider.</param>
    /// <param name="hasPassword">Whether the user has a password set.</param>
    /// <param name="otherExternalProvidersCount">The number of other external providers linked.</param>
    /// <returns>A Result indicating success or failure.</returns>
    Result ValidateProviderUnlinking(
        User user,
        bool hasPassword,
        int otherExternalProvidersCount);
}
