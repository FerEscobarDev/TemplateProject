using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Application.Users.Shared;
using TemplateProject.Application.Users.SocialAuth.GoogleLogin;
using TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;
using TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;
using TemplateProject.Application.Users.SocialAuth.GetLinkedProviders;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AdvancedFeatures;

/// <summary>
/// Integration tests for OAuth/Social Authentication features.
///
/// NOTE: These tests require mocking the Google OAuth token validation service
/// because real integration with Google OAuth requires:
/// 1. Valid Google OAuth credentials
/// 2. Real Google ID tokens
/// 3. Network connectivity to Google's servers
///
/// IMPLEMENTATION APPROACH:
/// - Tests are SKIPPED by default (using [Fact(Skip = "...")])
/// - To enable these tests, you must:
///   1. Implement a FakeGoogleAuthService in the test infrastructure
///   2. Configure IntegrationTestWebAppFactory to replace IGoogleAuthService with the fake
///   3. Remove the Skip attribute from tests
///
/// MOCK STRATEGY:
/// The FakeGoogleAuthService should:
/// - Accept test tokens like "test-valid-google-token"
/// - Return predefined Google user claims (email, name, sub)
/// - Simulate validation failures for invalid tokens
/// - Not require network connectivity
///
/// See: tests/TemplateProject.Integration.Tests/Infrastructure/FakeGoogleAuthService.cs (to be created)
/// </summary>
public class OAuthIntegrationTests : IntegrationTestBase
{
    public OAuthIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    #region Test 1-2: Google Login - New User Creation

    [Fact]
    public async Task GoogleLogin_WithValidToken_ShouldCreateNewUserAndReturnTokens()
    {
        // Arrange: Prepare Google login command with test token
        var command = new GoogleLoginCommand
        {
            GoogleIdToken = "test-valid-google-token",
            DeviceType = "Desktop",
            OperatingSystem = "Windows 11",
            Browser = "Chrome",
            UserAgent = "Mozilla/5.0",
            IpAddress = "192.168.1.100"
        };

        // Act: Login with Google
        var response = await Client.PostAsJsonAsync("/api/auth/google", command);

        // Assert: Should create new user and return JWT tokens
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthenticationResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();

        // Verify user was created in database
        var user = await DbContext.Users
            .Include(u => u.ExternalIdentities)
            .FirstOrDefaultAsync(u => u.Email.Value == "testuser@gmail.com"); // From mock

        user.Should().NotBeNull();
        user!.ExternalIdentities.Should().ContainSingle();
        user.ExternalIdentities.First().Provider.ProviderName.Should().Be("google");
        user.EmailConfirmed.Should().BeTrue(); // OAuth users are pre-confirmed
    }

    [Fact]
    public async Task GoogleLogin_WithInvalidToken_ShouldReturnBadRequest()
    {
        // Arrange: Invalid Google ID token
        var command = new GoogleLoginCommand
        {
            GoogleIdToken = "invalid-token-format",
            DeviceType = "Desktop"
        };

        // Act: Attempt login with invalid token
        var response = await Client.PostAsJsonAsync("/api/auth/google", command);

        // Assert: Should fail with bad request
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("invalid");
    }

    #endregion

    #region Test 3-4: Google Login - Existing User

    [Fact]
    public async Task GoogleLogin_ForExistingUser_ShouldLoginSuccessfully()
    {
        // Arrange: Create user with existing Google external identity
        var user = await SeedUserAsync(
            email: "testuser@gmail.com",
            username: "testuser",
            isEmailConfirmed: true
        );

        // Create external identity manually
        var externalProvider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "google-user-123");
        var externalIdentity = ExternalIdentity.Link(user.Id, externalProvider.Value, "testuser@gmail.com", "Test User");
        DbContext.Set<ExternalIdentity>().Add(externalIdentity.Value);
        await DbContext.SaveChangesAsync();

        var command = new GoogleLoginCommand
        {
            GoogleIdToken = "test-valid-google-token", // Mock will return google-user-123
            DeviceType = "Desktop"
        };

        // Act: Login with Google
        var response = await Client.PostAsJsonAsync("/api/auth/google", command);

        // Assert: Should login successfully
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthenticationResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GoogleLogin_CreatesDuplicateSession_ShouldAllowMultipleSessions()
    {
        // Arrange: User with existing session
        var user = await SeedUserAsync(email: "testuser@gmail.com", isEmailConfirmed: true);

        var externalProvider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "google-user-123");
        var externalIdentity = ExternalIdentity.Link(user.Id, externalProvider.Value, "testuser@gmail.com", "Test User");
        DbContext.Set<ExternalIdentity>().Add(externalIdentity.Value);
        await DbContext.SaveChangesAsync();

        // First login
        var command1 = new GoogleLoginCommand { GoogleIdToken = "test-valid-google-token", DeviceType = "Desktop" };
        await Client.PostAsJsonAsync("/api/auth/google", command1);

        // Act: Second login from different device
        var command2 = new GoogleLoginCommand { GoogleIdToken = "test-valid-google-token", DeviceType = "Mobile" };
        var response = await Client.PostAsJsonAsync("/api/auth/google", command2);

        // Assert: Should allow multiple sessions
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var sessions = await DbContext.RefreshTokens.Where(rt => rt.UserId == user.Id).ToListAsync();
        sessions.Should().HaveCount(2);
    }

    #endregion

    #region Test 5-6: Link External Provider

    [Fact]
    public async Task LinkExternalProvider_ToExistingUser_ShouldSucceed()
    {
        // Arrange: Create existing user and authenticate
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        var command = new LinkExternalProviderCommand
        {
            UserId = user.Id,
            ProviderName = "google",
            GoogleIdToken = "test-valid-google-token"
        };

        // Act: Link Google account
        var response = await Client.PostAsJsonAsync("/api/users/external-providers", command);

        // Assert: Should link successfully
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify external identity was created
        var externalIdentity = await DbContext.Set<ExternalIdentity>()
            .FirstOrDefaultAsync(ei => ei.UserId == user.Id && ei.Provider.ProviderName == "google");

        externalIdentity.Should().NotBeNull();
        externalIdentity!.Provider.ProviderId.Should().Be("google-user-123"); // From mock
    }

    [Fact]
    public async Task LinkExternalProvider_DuplicateProvider_ShouldReturnConflict()
    {
        // Arrange: User with existing Google link
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        // Link first time
        var externalProvider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "google-user-123");
        var externalIdentity = ExternalIdentity.Link(user.Id, externalProvider.Value, "user@example.com", "Test User");
        DbContext.Set<ExternalIdentity>().Add(externalIdentity.Value);
        await DbContext.SaveChangesAsync();

        // Attempt to link again
        var command = new LinkExternalProviderCommand
        {
            UserId = user.Id,
            ProviderName = "google",
            GoogleIdToken = "test-valid-google-token"
        };

        // Act: Attempt duplicate link
        var response = await Client.PostAsJsonAsync("/api/users/external-providers", command);

        // Assert: Should return conflict
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    #endregion

    #region Test 7-8: Unlink External Provider

    [Fact]
    public async Task UnlinkExternalProvider_WithValidProvider_ShouldSucceed()
    {
        // Arrange: User with linked Google account
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        // Link Google account first
        var externalProvider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "google-user-123");
        var externalIdentity = ExternalIdentity.Link(user.Id, externalProvider.Value, "user@example.com", "Test User");
        DbContext.Set<ExternalIdentity>().Add(externalIdentity.Value);
        await DbContext.SaveChangesAsync();

        var command = new UnlinkExternalProviderCommand
        {
            UserId = user.Id,
            ProviderName = "google",
            ProviderId = "google-user-123"
        };

        // Act: Unlink Google account
        var response = await Client.DeleteAsync($"/api/users/external-providers/{command.ProviderName}?userId={command.UserId}");

        // Assert: Should unlink successfully
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify external identity was removed
        var removedIdentity = await DbContext.Set<ExternalIdentity>()
            .FirstOrDefaultAsync(ei => ei.UserId == user.Id && ei.Provider.ProviderName == "google");

        removedIdentity.Should().BeNull();
    }

    [Fact]
    public async Task UnlinkExternalProvider_NonExistentProvider_ShouldReturnNotFound()
    {
        // Arrange: User without any linked providers
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        // Act: Attempt to unlink non-existent provider
        var response = await Client.DeleteAsync($"/api/users/external-providers/google?userId={user.Id}");

        // Assert: Should return not found
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Test 9-10: Get Linked Providers

    [Fact]
    public async Task GetLinkedProviders_WithMultipleProviders_ShouldReturnAll()
    {
        // Arrange: User with multiple linked providers
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        // Link multiple providers
        var googleProvider = Domain.Users.ValueObjects.ExternalProvider.Create("google", "google-user-123");
        var facebookProvider = Domain.Users.ValueObjects.ExternalProvider.Create("facebook", "facebook-user-456");

        var googleIdentity = ExternalIdentity.Link(user.Id, googleProvider.Value, "user@example.com", "Test User");
        var facebookIdentity = ExternalIdentity.Link(user.Id, facebookProvider.Value, "user@example.com", "Test User");

        DbContext.Set<ExternalIdentity>().AddRange(googleIdentity.Value, facebookIdentity.Value);
        await DbContext.SaveChangesAsync();

        // Act: Get linked providers
        var response = await Client.GetAsync($"/api/users/external-providers?userId={user.Id}");

        // Assert: Should return all linked providers
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<LinkedProvidersResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.LinkedProviders.Should().HaveCount(2);
        result.LinkedProviders.Should().Contain(p => p.ProviderName == "google");
        result.LinkedProviders.Should().Contain(p => p.ProviderName == "facebook");
    }

    [Fact]
    public async Task GetLinkedProviders_WithNoProviders_ShouldReturnEmptyList()
    {
        // Arrange: User without any linked providers
        var user = await SeedUserAsync(email: "user@example.com", isEmailConfirmed: true);
        var token = JwtTokenService.GenerateAccessToken(user);
        SetAuthorizationHeader(token);

        // Act: Get linked providers
        var response = await Client.GetAsync($"/api/users/external-providers?userId={user.Id}");

        // Assert: Should return empty list
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<LinkedProvidersResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.LinkedProviders.Should().BeEmpty();
    }

    #endregion
}

/*
 * IMPLEMENTATION GUIDE FOR FakeGoogleAuthService:
 *
 * Create this file: tests/TemplateProject.Integration.Tests/Infrastructure/FakeGoogleAuthService.cs
 *
 * Example implementation:
 *
 * public class FakeGoogleAuthService : IGoogleAuthService
 * {
 *     public async Task<Result<GoogleUserClaims>> ValidateGoogleTokenAsync(string idToken)
 *     {
 *         // Simulate validation logic
 *         if (idToken == "test-valid-google-token")
 *         {
 *             return Result.Success(new GoogleUserClaims
 *             {
 *                 Sub = "google-user-123",
 *                 Email = "testuser@gmail.com",
 *                 EmailVerified = true,
 *                 Name = "Test User",
 *                 GivenName = "Test",
 *                 FamilyName = "User",
 *                 Picture = "https://example.com/picture.jpg"
 *             });
 *         }
 *
 *         return Result.Failure<GoogleUserClaims>(OAuthErrors.InvalidIdToken());
 *     }
 * }
 *
 * Then update IntegrationTestWebAppFactory.ConfigureTestServices:
 *
 * services.RemoveAll(typeof(IGoogleAuthService));
 * services.AddSingleton<IGoogleAuthService, FakeGoogleAuthService>();
 *
 * Finally, remove the Skip attribute from all tests in this class.
 */
