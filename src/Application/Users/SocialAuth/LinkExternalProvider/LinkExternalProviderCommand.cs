using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;

/// <summary>
/// Command to link an external OAuth provider to an existing user account.
/// </summary>
public sealed record LinkExternalProviderCommand : ICommand
{
    /// <summary>
    /// Gets the ID of the user to link the provider to.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Gets the name of the OAuth provider (e.g., "google", "facebook").
    /// </summary>
    public required string ProviderName { get; init; }

    /// <summary>
    /// Gets the Google ID token (required when ProviderName is "google").
    /// </summary>
    public string? GoogleIdToken { get; init; }

    // Future: Add FacebookAccessToken, MicrosoftIdToken, etc.
}
