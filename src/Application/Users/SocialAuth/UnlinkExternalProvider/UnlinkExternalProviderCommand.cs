using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;

/// <summary>
/// Command to unlink an external OAuth provider from a user account.
/// </summary>
public sealed record UnlinkExternalProviderCommand : ICommand
{
    /// <summary>
    /// Gets the ID of the user to unlink the provider from.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Gets the name of the OAuth provider to unlink (e.g., "google", "facebook").
    /// </summary>
    public required string ProviderName { get; init; }

    /// <summary>
    /// Gets the provider's unique identifier for the user.
    /// </summary>
    public required string ProviderId { get; init; }
}
