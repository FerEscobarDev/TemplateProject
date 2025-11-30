using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Infrastructure.Services;

/// <summary>
/// Service for validating Google OAuth ID tokens using Google's official library.
/// </summary>
internal sealed class GoogleAuthService : IGoogleAuthService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleAuthService> _logger;
    private readonly string? _clientId;

    public GoogleAuthService(
        IConfiguration configuration,
        ILogger<GoogleAuthService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        _clientId = _configuration["GoogleAuth:ClientId"];
    }

    /// <inheritdoc/>
    public async Task<Result<GoogleUserInfo>> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(idToken))
            {
                return Result.Failure<GoogleUserInfo>(Error.Validation(
                    "GoogleAuth.InvalidToken",
                    "Google ID token is required."));
            }

            if (string.IsNullOrWhiteSpace(_clientId))
            {
                _logger.LogError("Google OAuth client ID is not configured in appsettings");
                return Result.Failure<GoogleUserInfo>(Error.Problem(
                    "GoogleAuth.ConfigurationError",
                    "Google OAuth is not properly configured."));
            }

            // Validate the Google ID token
            var validationSettings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { _clientId }
            };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(idToken, validationSettings);
            }
            catch (InvalidJwtException ex)
            {
                _logger.LogWarning(ex, "Invalid Google ID token provided");
                return Result.Failure<GoogleUserInfo>(Error.Validation(
                    "GoogleAuth.InvalidToken",
                    "The provided Google ID token is invalid or expired."));
            }

            // Extract user information from the payload
            var googleUserInfo = new GoogleUserInfo
            {
                GoogleId = payload.Subject,
                Email = payload.Email,
                EmailVerified = payload.EmailVerified,
                FirstName = payload.GivenName ?? "User",
                LastName = payload.FamilyName,
                FullName = payload.Name,
                ProfilePictureUrl = payload.Picture,
                Locale = payload.Locale
            };

            // Validate required claims
            if (string.IsNullOrWhiteSpace(googleUserInfo.GoogleId))
            {
                _logger.LogWarning("Google ID token missing subject claim");
                return Result.Failure<GoogleUserInfo>(Error.Validation(
                    "GoogleAuth.MissingClaims",
                    "Google ID token is missing required claims."));
            }

            if (string.IsNullOrWhiteSpace(googleUserInfo.Email))
            {
                _logger.LogWarning("Google ID token missing email claim for subject: {GoogleId}", googleUserInfo.GoogleId);
                return Result.Failure<GoogleUserInfo>(Error.Validation(
                    "GoogleAuth.MissingEmail",
                    "Google account must have an email address."));
            }

            if (!googleUserInfo.EmailVerified)
            {
                _logger.LogWarning("Google email not verified for subject: {GoogleId}", googleUserInfo.GoogleId);
                return Result.Failure<GoogleUserInfo>(Error.Validation(
                    "GoogleAuth.EmailNotVerified",
                    "Google email must be verified to use this service."));
            }

            _logger.LogInformation(
                "Successfully validated Google ID token for user: {Email} (GoogleId: {GoogleId})",
                googleUserInfo.Email,
                googleUserInfo.GoogleId);

            return Result.Success(googleUserInfo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error validating Google ID token");
            return Result.Failure<GoogleUserInfo>(Error.Problem(
                "GoogleAuth.ValidationError",
                "An unexpected error occurred while validating the Google ID token."));
        }
    }
}
