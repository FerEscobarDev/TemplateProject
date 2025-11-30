using TemplateProject.Application.Abstractions.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Integration.Tests.Infrastructure;

/// <summary>
/// Fake implementation of IGoogleAuthService for integration testing.
/// Simulates Google OAuth token validation without requiring real Google API calls.
///
/// This fake service accepts predefined test tokens and returns mock Google user information,
/// enabling OAuth integration tests to run without external dependencies.
/// </summary>
public class FakeGoogleAuthService : IGoogleAuthService
{
    // Predefined test tokens for different scenarios
    private const string ValidGoogleToken = "test-valid-google-token";
    private const string ValidGoogleToken2 = "test-valid-google-token-2";
    private const string InvalidToken = "invalid-token-format";

    /// <summary>
    /// Validates a Google ID token and returns user information.
    /// Simulates real Google OAuth validation with predefined test data.
    /// </summary>
    /// <param name="idToken">The Google ID token to validate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Google user information if validation succeeds, error result otherwise</returns>
    public Task<Result<GoogleUserInfo>> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        // Simulate validation based on predefined tokens
        return idToken switch
        {
            ValidGoogleToken => Task.FromResult(Result.Success(new GoogleUserInfo
            {
                GoogleId = "google-user-123",
                Email = "testuser@gmail.com",
                EmailVerified = true,
                FirstName = "Test",
                LastName = "User",
                FullName = "Test User",
                ProfilePictureUrl = "https://example.com/picture.jpg",
                Locale = "en"
            })),

            ValidGoogleToken2 => Task.FromResult(Result.Success(new GoogleUserInfo
            {
                GoogleId = "google-user-456",
                Email = "testuser2@gmail.com",
                EmailVerified = true,
                FirstName = "Test",
                LastName = "User Two",
                FullName = "Test User Two",
                ProfilePictureUrl = "https://example.com/picture2.jpg",
                Locale = "en"
            })),

            InvalidToken => Task.FromResult(
                Result.Failure<GoogleUserInfo>(
                    Error.Validation("OAuth.InvalidIdToken", "The provided Google ID token is invalid or malformed")
                )
            ),

            _ => Task.FromResult(
                Result.Failure<GoogleUserInfo>(
                    Error.Validation("OAuth.InvalidIdToken", "The provided Google ID token is invalid or malformed")
                )
            )
        };
    }
}
