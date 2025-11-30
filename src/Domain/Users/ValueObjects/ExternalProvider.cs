using System.Text.RegularExpressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

/// <summary>
/// Value object representing an external OAuth provider (Google, Facebook, Microsoft, etc.)
/// Used for social authentication and account linking.
/// </summary>
public sealed class ExternalProvider : ValueObject
{
    private static readonly Regex ProviderNameRegex = new(
        @"^[a-zA-Z0-9_-]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Gets the provider name (e.g., "google", "facebook", "microsoft").
    /// </summary>
    public string ProviderName { get; }

    /// <summary>
    /// Gets the external provider's unique identifier for the user.
    /// </summary>
    public string ProviderId { get; }

    /// <summary>
    /// Gets the display name for the provider (e.g., "Google", "Facebook").
    /// </summary>
    public string DisplayName { get; }

    private ExternalProvider(string providerName, string providerId, string displayName)
    {
        ProviderName = providerName;
        ProviderId = providerId;
        DisplayName = displayName;
    }

    /// <summary>
    /// Creates a new ExternalProvider instance with validation.
    /// </summary>
    /// <param name="providerName">The provider name (e.g., "google").</param>
    /// <param name="providerId">The external provider's unique identifier for the user.</param>
    /// <param name="displayName">The display name for the provider (optional).</param>
    /// <returns>A Result containing the ExternalProvider or an error.</returns>
    public static Result<ExternalProvider> Create(string? providerName, string? providerId, string? displayName = null)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderNameEmpty());

        providerName = providerName.Trim().ToLowerInvariant();

        if (providerName.Length < 2)
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderNameTooShort());

        if (providerName.Length > 50)
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderNameTooLong());

        if (!ProviderNameRegex.IsMatch(providerName))
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderNameInvalid());

        if (string.IsNullOrWhiteSpace(providerId))
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderIdEmpty());

        providerId = providerId.Trim();

        if (providerId.Length > 256)
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.ProviderIdTooLong());

        // Use providerName as displayName if not provided
        displayName = string.IsNullOrWhiteSpace(displayName)
            ? char.ToUpperInvariant(providerName[0]) + providerName.Substring(1)
            : displayName.Trim();

        if (displayName.Length > 100)
            return Result.Failure<ExternalProvider>(UserErrors.ExternalProvider.DisplayNameTooLong());

        return Result.Success(new ExternalProvider(providerName, providerId, displayName));
    }

    /// <summary>
    /// Creates a Google OAuth provider instance.
    /// </summary>
    /// <param name="googleId">The Google user ID.</param>
    /// <returns>A Result containing the ExternalProvider or an error.</returns>
    public static Result<ExternalProvider> CreateGoogle(string googleId)
    {
        return Create("google", googleId, "Google");
    }

    /// <summary>
    /// Creates a Facebook OAuth provider instance.
    /// </summary>
    /// <param name="facebookId">The Facebook user ID.</param>
    /// <returns>A Result containing the ExternalProvider or an error.</returns>
    public static Result<ExternalProvider> CreateFacebook(string facebookId)
    {
        return Create("facebook", facebookId, "Facebook");
    }

    /// <summary>
    /// Creates a Microsoft OAuth provider instance.
    /// </summary>
    /// <param name="microsoftId">The Microsoft user ID.</param>
    /// <returns>A Result containing the ExternalProvider or an error.</returns>
    public static Result<ExternalProvider> CreateMicrosoft(string microsoftId)
    {
        return Create("microsoft", microsoftId, "Microsoft");
    }

    /// <summary>
    /// Checks if this provider is a Google provider.
    /// </summary>
    public bool IsGoogle() => ProviderName.Equals("google", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Checks if this provider is a Facebook provider.
    /// </summary>
    public bool IsFacebook() => ProviderName.Equals("facebook", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Checks if this provider is a Microsoft provider.
    /// </summary>
    public bool IsMicrosoft() => ProviderName.Equals("microsoft", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a formatted display string for the provider.
    /// </summary>
    public string GetDisplayText() => $"{DisplayName} ({ProviderId})";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return ProviderName.ToLowerInvariant();
        yield return ProviderId;
    }

    public override string ToString() => GetDisplayText();
}
