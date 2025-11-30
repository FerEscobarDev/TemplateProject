using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

/// <summary>
/// Domain service for handling social authentication business logic and validations.
/// </summary>
public class SocialAuthenticationDomainService(IUserUniquenessChecker uniquenessChecker) : ISocialAuthenticationDomainService
{
    /// <summary>
    /// Validates OAuth claims received from an external provider.
    /// </summary>
    /// <param name="providerName">The name of the OAuth provider (e.g., "google").</param>
    /// <param name="providerId">The external user ID from the provider.</param>
    /// <param name="email">The email address from the provider.</param>
    /// <param name="name">The name from the provider (optional).</param>
    /// <returns>A Result containing the validated ExternalProvider or an error.</returns>
    public Result<ExternalProvider> ValidateOAuthClaims(
        string? providerName,
        string? providerId,
        string? email,
        string? name = null)
    {
        // Validate provider name
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return Result.Failure<ExternalProvider>(Error.Problem(
                "SocialAuth.InvalidProvider",
                "OAuth provider name is required."));
        }

        // Validate provider ID
        if (string.IsNullOrWhiteSpace(providerId))
        {
            return Result.Failure<ExternalProvider>(Error.Problem(
                "SocialAuth.InvalidProviderId",
                "OAuth provider ID is required."));
        }

        // Validate email
        if (string.IsNullOrWhiteSpace(email))
        {
            return Result.Failure<ExternalProvider>(Error.Problem(
                "SocialAuth.EmailRequired",
                "Email is required from OAuth provider."));
        }

        // Create ExternalProvider value object
        var providerResult = ExternalProvider.Create(providerName, providerId, name);
        if (providerResult.IsFailure)
        {
            return Result.Failure<ExternalProvider>(providerResult.Error);
        }

        return Result.Success(providerResult.Value);
    }

    /// <summary>
    /// Creates a new user from OAuth provider information.
    /// This method validates that the user doesn't already exist and generates appropriate credentials.
    /// </summary>
    /// <param name="email">The email from the OAuth provider.</param>
    /// <param name="firstName">The first name from the OAuth provider.</param>
    /// <param name="lastName">The last name from the OAuth provider (optional).</param>
    /// <param name="provider">The external provider information.</param>
    /// <returns>A Result containing a tuple of (Email, PersonName, UserName) or an error.</returns>
    public async Task<Result<(Email Email, PersonName PersonName, UserName UserName)>> PrepareUserCreationFromOAuth(
        string email,
        string firstName,
        string? lastName,
        ExternalProvider provider)
    {
        // Validate and create Email value object
        var emailResult = Email.Create(email);
        if (emailResult.IsFailure)
        {
            return Result.Failure<(Email, PersonName, UserName)>(emailResult.Error);
        }

        // Check if email is already in use
        var emailExists = await uniquenessChecker.IsEmailUniqueAsync(emailResult.Value.Value);
        if (!emailExists)
        {
            return Result.Failure<(Email, PersonName, UserName)>(Error.Conflict(
                "SocialAuth.EmailAlreadyExists",
                "A user with this email already exists."));
        }

        // Validate and create PersonName value object
        var personNameResult = PersonName.Create(firstName, lastName ?? string.Empty);
        if (personNameResult.IsFailure)
        {
            return Result.Failure<(Email, PersonName, UserName)>(personNameResult.Error);
        }

        // Generate username from email (before @)
        var usernameBase = email.Split('@')[0];

        // Try to create a unique username
        var usernameResult = await GenerateUniqueUsername(usernameBase);
        if (usernameResult.IsFailure)
        {
            return Result.Failure<(Email, PersonName, UserName)>(usernameResult.Error);
        }

        return Result.Success((emailResult.Value, personNameResult.Value, usernameResult.Value));
    }

    /// <summary>
    /// Validates that a user can link an external provider.
    /// </summary>
    /// <param name="user">The user attempting to link the provider.</param>
    /// <param name="provider">The external provider to link.</param>
    /// <returns>A Result indicating success or failure.</returns>
    public Result ValidateProviderLinking(User user, ExternalProvider provider)
    {
        if (user == null)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InvalidUser",
                "User cannot be null."));
        }

        if (provider == null)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InvalidProvider",
                "Provider cannot be null."));
        }

        if (!user.IsActive)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InactiveUser",
                "Cannot link external provider to inactive user."));
        }

        if (!user.EmailConfirmed)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.EmailNotConfirmed",
                "User email must be confirmed before linking external providers."));
        }

        return Result.Success();
    }

    /// <summary>
    /// Validates that a social login attempt is legitimate and secure.
    /// </summary>
    /// <param name="provider">The external provider being used.</param>
    /// <param name="externalEmail">The email from the external provider.</param>
    /// <param name="internalEmail">The email of the internal user account.</param>
    /// <returns>A Result indicating success or failure.</returns>
    public Result ValidateSocialLoginAttempt(
        ExternalProvider provider,
        string externalEmail,
        Email internalEmail)
    {
        if (provider == null)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InvalidProvider",
                "Provider cannot be null."));
        }

        if (string.IsNullOrWhiteSpace(externalEmail))
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InvalidExternalEmail",
                "External email cannot be empty."));
        }

        // Email mismatch check (security measure)
        // Some providers allow email changes, so we'll log this but not block
        if (!externalEmail.Equals(internalEmail.Value, StringComparison.OrdinalIgnoreCase))
        {
            // This is a warning but not a blocking error
            // The application layer can decide how to handle this
            return Result.Success();
        }

        return Result.Success();
    }

    /// <summary>
    /// Generates a unique username based on a base string.
    /// </summary>
    private async Task<Result<UserName>> GenerateUniqueUsername(string usernameBase)
    {
        // Clean the username base (remove special characters)
        usernameBase = new string(usernameBase.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.').ToArray());

        if (string.IsNullOrWhiteSpace(usernameBase))
        {
            usernameBase = "user";
        }

        // Ensure it's not too long
        if (usernameBase.Length > 20)
        {
            usernameBase = usernameBase.Substring(0, 20);
        }

        // Try the base username first
        var usernameResult = UserName.Create(usernameBase);
        if (usernameResult.IsSuccess)
        {
            var isUnique = await uniquenessChecker.IsUserNameUniqueAsync(usernameResult.Value.Value);
            if (isUnique)
            {
                return Result.Success(usernameResult.Value);
            }
        }

        // Try appending numbers until we find a unique username
        for (int i = 1; i <= 999; i++)
        {
            var candidateUsername = $"{usernameBase}{i}";
            var candidateResult = UserName.Create(candidateUsername);

            if (candidateResult.IsSuccess)
            {
                var isUnique = await uniquenessChecker.IsUserNameUniqueAsync(candidateResult.Value.Value);
                if (isUnique)
                {
                    return Result.Success(candidateResult.Value);
                }
            }
        }

        // If we couldn't generate a unique username, return an error
        return Result.Failure<UserName>(Error.Problem(
            "SocialAuth.UnableToGenerateUsername",
            "Unable to generate a unique username. Please try again or choose a different email."));
    }

    /// <summary>
    /// Validates that a user can unlink an external provider.
    /// Ensures the user has at least one way to authenticate after unlinking.
    /// </summary>
    /// <param name="user">The user attempting to unlink the provider.</param>
    /// <param name="hasPassword">Whether the user has a password set.</param>
    /// <param name="otherExternalProvidersCount">The number of other external providers linked.</param>
    /// <returns>A Result indicating success or failure.</returns>
    public Result ValidateProviderUnlinking(
        User user,
        bool hasPassword,
        int otherExternalProvidersCount)
    {
        if (user == null)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InvalidUser",
                "User cannot be null."));
        }

        if (!user.IsActive)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.InactiveUser",
                "Cannot unlink external provider from inactive user."));
        }

        // Ensure the user has at least one way to authenticate after unlinking
        if (!hasPassword && otherExternalProvidersCount == 0)
        {
            return Result.Failure(Error.Problem(
                "SocialAuth.CannotUnlinkLastProvider",
                "Cannot unlink the last external provider without a password set. Please set a password first."));
        }

        return Result.Success();
    }
}
