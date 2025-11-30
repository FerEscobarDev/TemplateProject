using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Services;

/// <summary>
/// Service for validating Google OAuth ID tokens and extracting user information.
/// </summary>
public interface IGoogleAuthService
{
    /// <summary>
    /// Validates a Google ID token and extracts user information.
    /// </summary>
    /// <param name="idToken">The Google ID token to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A Result containing GoogleUserInfo or an error.</returns>
    Task<Result<GoogleUserInfo>> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO containing user information extracted from a Google ID token.
/// </summary>
public sealed record GoogleUserInfo
{
    /// <summary>
    /// Gets the Google user ID (subject identifier).
    /// </summary>
    public required string GoogleId { get; init; }

    /// <summary>
    /// Gets the user's email address.
    /// </summary>
    public required string Email { get; init; }

    /// <summary>
    /// Gets whether the email has been verified by Google.
    /// </summary>
    public required bool EmailVerified { get; init; }

    /// <summary>
    /// Gets the user's first name (given name).
    /// </summary>
    public required string FirstName { get; init; }

    /// <summary>
    /// Gets the user's last name (family name).
    /// </summary>
    public string? LastName { get; init; }

    /// <summary>
    /// Gets the user's full name.
    /// </summary>
    public string? FullName { get; init; }

    /// <summary>
    /// Gets the URL of the user's profile picture.
    /// </summary>
    public string? ProfilePictureUrl { get; init; }

    /// <summary>
    /// Gets the user's preferred locale.
    /// </summary>
    public string? Locale { get; init; }
}
