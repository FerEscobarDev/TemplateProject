using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.Shared;

namespace TemplateProject.Application.Users.SocialAuth.GoogleLogin;

/// <summary>
/// Command to authenticate a user using Google OAuth.
/// </summary>
public sealed record GoogleLoginCommand : ICommand<AuthenticationResponse>
{
    /// <summary>
    /// Gets the Google ID token received from Google OAuth.
    /// </summary>
    public required string GoogleIdToken { get; init; }

    /// <summary>
    /// Gets optional device information for session tracking.
    /// </summary>
    public string? DeviceType { get; init; }

    /// <summary>
    /// Gets optional operating system information.
    /// </summary>
    public string? OperatingSystem { get; init; }

    /// <summary>
    /// Gets optional browser information.
    /// </summary>
    public string? Browser { get; init; }

    /// <summary>
    /// Gets optional user agent string.
    /// </summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// Gets optional IP address for session tracking.
    /// </summary>
    public string? IpAddress { get; init; }
}
