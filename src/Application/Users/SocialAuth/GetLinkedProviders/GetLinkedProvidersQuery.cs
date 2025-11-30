using TemplateProject.Application.Abstractions.Messaging;

namespace TemplateProject.Application.Users.SocialAuth.GetLinkedProviders;

/// <summary>
/// Query to get all linked external providers for a user.
/// </summary>
public sealed record GetLinkedProvidersQuery : IQuery<LinkedProvidersResponse>
{
    /// <summary>
    /// Gets the ID of the user to retrieve linked providers for.
    /// </summary>
    public required Guid UserId { get; init; }
}

/// <summary>
/// Response containing the user's linked external providers.
/// </summary>
public sealed record LinkedProvidersResponse
{
    /// <summary>
    /// Gets the user ID.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Gets the list of linked external providers.
    /// </summary>
    public required List<LinkedProviderDto> LinkedProviders { get; init; }

    /// <summary>
    /// Gets whether the user has a password set.
    /// </summary>
    public required bool HasPassword { get; init; }

    /// <summary>
    /// Gets whether the user can unlink providers (has password or multiple providers).
    /// </summary>
    public required bool CanUnlinkProviders { get; init; }
}

/// <summary>
/// DTO for a linked external provider.
/// </summary>
public sealed record LinkedProviderDto
{
    /// <summary>
    /// Gets the external identity ID.
    /// </summary>
    public required Guid ExternalIdentityId { get; init; }

    /// <summary>
    /// Gets the provider name (e.g., "google", "facebook").
    /// </summary>
    public required string ProviderName { get; init; }

    /// <summary>
    /// Gets the display name of the provider.
    /// </summary>
    public required string ProviderDisplayName { get; init; }

    /// <summary>
    /// Gets the external email associated with this provider.
    /// </summary>
    public required string ExternalEmail { get; init; }

    /// <summary>
    /// Gets the external name (if available).
    /// </summary>
    public string? ExternalName { get; init; }

    /// <summary>
    /// Gets the date and time when this provider was linked.
    /// </summary>
    public required DateTime LinkedAt { get; init; }

    /// <summary>
    /// Gets the date and time when this provider was last used.
    /// </summary>
    public required DateTime LastUsedAt { get; init; }

    /// <summary>
    /// Gets whether this provider is currently active.
    /// </summary>
    public required bool IsActive { get; init; }
}
