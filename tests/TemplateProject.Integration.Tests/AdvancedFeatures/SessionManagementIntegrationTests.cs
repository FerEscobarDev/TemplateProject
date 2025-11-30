using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Users.Sessions.Commands;
using TemplateProject.Application.Users.Sessions.Queries;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Integration.Tests.Infrastructure;

namespace TemplateProject.Integration.Tests.AdvancedFeatures;

/// <summary>
/// Integration tests for Session Management features.
/// Tests active session tracking, session history, device info, and session revocation.
/// </summary>
public class SessionManagementIntegrationTests : IntegrationTestBase
{
    public SessionManagementIntegrationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    #region Helper Methods

    /// <summary>
    /// Creates a refresh token (session) for a user with specific device information.
    /// </summary>
    private async Task<RefreshToken> SeedRefreshTokenAsync(
        User user,
        string deviceType = "Desktop",
        string os = "Windows 11",
        string browser = "Chrome",
        string ipAddress = "192.168.1.100",
        string location = "New York, US",
        bool isRevoked = false)
    {
        var deviceInfo = DeviceInfo.Create(deviceType, os, browser, "Mozilla/5.0");
        if (deviceInfo.IsFailure)
            throw new InvalidOperationException($"Failed to create device info: {deviceInfo.Error.Code}");

        var sessionMetadata = SessionMetadata.Create(ipAddress, location, DateTime.UtcNow);
        if (sessionMetadata.IsFailure)
            throw new InvalidOperationException($"Failed to create session metadata: {sessionMetadata.Error.Code}");

        var token = CryptographyService.GenerateSecureToken();
        var tokenHash = CryptographyService.Hash(token);

        var refreshToken = RefreshToken.Create(
            tokenHash: tokenHash,
            expiresAt: DateTime.UtcNow.AddDays(7),
            userId: user.Id,
            deviceInfo: deviceInfo.Value,
            sessionMetadata: sessionMetadata.Value
        );

        if (isRevoked)
        {
            refreshToken.Revoke("Test revocation");
        }

        DbContext.RefreshTokens.Add(refreshToken);
        await DbContext.SaveChangesAsync();

        return refreshToken;
    }

    /// <summary>
    /// Gets a valid JWT token for the given user.
    /// </summary>
    private async Task<string> GetAuthTokenAsync(Guid userId)
    {
        var user = await DbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            throw new InvalidOperationException("User not found");

        var token = JwtTokenService.GenerateAccessToken(user);
        return token;
    }

    #endregion

    #region Test 1-2: Get Active Sessions

    [Fact]
    public async Task GetActiveSessions_WithMultipleSessions_ShouldReturnAllActiveSessionsWithDeviceInfo()
    {
        // Arrange: Create user with multiple active sessions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Create multiple sessions with different devices
        await SeedRefreshTokenAsync(user, deviceType: "Desktop", os: "Windows 11", browser: "Chrome");
        await SeedRefreshTokenAsync(user, deviceType: "Mobile", os: "iOS 17", browser: "Safari");
        await SeedRefreshTokenAsync(user, deviceType: "Tablet", os: "iPadOS", browser: "Safari");

        // Act: Get active sessions
        var response = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");

        // Assert: Verify response
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.TotalActiveSessions.Should().Be(3);
        result.Sessions.Should().HaveCount(3);

        // Verify device information
        result.Sessions.Should().Contain(s => s.DeviceType == "Desktop" && s.OS == "Windows 11");
        result.Sessions.Should().Contain(s => s.DeviceType == "Mobile" && s.OS == "iOS 17");
        result.Sessions.Should().Contain(s => s.DeviceType == "Tablet" && s.OS == "iPadOS");

        // Verify all sessions have metadata
        result.Sessions.Should().OnlyContain(s => !string.IsNullOrEmpty(s.IPAddress));
        result.Sessions.Should().OnlyContain(s => !string.IsNullOrEmpty(s.Location));
    }

    [Fact]
    public async Task GetActiveSessions_WithRevokedSessions_ShouldExcludeRevokedSessions()
    {
        // Arrange: Create user with active and revoked sessions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Create active sessions
        await SeedRefreshTokenAsync(user, deviceType: "Desktop", browser: "Chrome", isRevoked: false);
        await SeedRefreshTokenAsync(user, deviceType: "Mobile", browser: "Safari", isRevoked: false);

        // Create revoked session
        await SeedRefreshTokenAsync(user, deviceType: "Tablet", browser: "Firefox", isRevoked: true);

        // Act: Get active sessions
        var response = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");

        // Assert: Should only return non-revoked sessions
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.TotalActiveSessions.Should().Be(2);
        result.Sessions.Should().HaveCount(2);
        result.Sessions.Should().NotContain(s => s.DeviceType == "Tablet");
    }

    #endregion

    #region Test 3-4: Get Session History

    [Fact]
    public async Task GetSessionHistory_WithMultipleSessions_ShouldReturnAllSessionsIncludingRevoked()
    {
        // Arrange: Create user with session history
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Create sessions with different states
        await SeedRefreshTokenAsync(user, deviceType: "Desktop", browser: "Chrome", isRevoked: false);
        await SeedRefreshTokenAsync(user, deviceType: "Mobile", browser: "Safari", isRevoked: true);
        await SeedRefreshTokenAsync(user, deviceType: "Tablet", browser: "Firefox", isRevoked: true);

        // Act: Get session history
        var response = await Client.GetAsync($"/api/users/sessions/{user.Id}/history");

        // Assert: Should return all sessions (active + revoked)
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SessionHistoryResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user.Id);
        result.TotalSessions.Should().Be(3);
        result.Sessions.Count(s => !s.WasRevoked).Should().Be(1);
        result.Sessions.Count(s => s.WasRevoked).Should().Be(2);
        result.Sessions.Should().HaveCount(3);
    }

    [Fact]
    public async Task GetSessionHistory_ForUserWithNoSessions_ShouldReturnEmptyHistory()
    {
        // Arrange: Create user without any sessions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Act: Get session history
        var response = await Client.GetAsync($"/api/users/sessions/{user.Id}/history");

        // Assert: Should return empty history
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<SessionHistoryResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.TotalSessions.Should().Be(0);
        result.Sessions.Count(s => !s.WasRevoked).Should().Be(0);
        result.Sessions.Count(s => s.WasRevoked).Should().Be(0);
        result.Sessions.Should().BeEmpty();
    }

    #endregion

    #region Test 5-6: Revoke Single Session

    [Fact]
    public async Task RevokeSession_WithValidSessionId_ShouldRevokeSession()
    {
        // Arrange: Create user with active session
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        var refreshToken = await SeedRefreshTokenAsync(user, deviceType: "Desktop", browser: "Chrome");

        var command = new RevokeSessionCommand(
            UserId: user.Id,
            SessionId: refreshToken.Id,
            Reason: "User requested session termination"
        );

        // Act: Revoke session
        var response = await Client.PostAsJsonAsync("/api/users/sessions/revoke", command);

        // Assert: Verify response and database state
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify session was revoked in database
        var revokedSession = await DbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Id == refreshToken.Id);

        revokedSession.Should().NotBeNull();
        revokedSession!.Revoked.Should().BeTrue();
        revokedSession.RevokedAt.Should().NotBeNull();
        revokedSession.RevokedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task RevokeSession_WithInvalidSessionId_ShouldReturnNotFound()
    {
        // Arrange: Create user
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        var command = new RevokeSessionCommand(
            UserId: user.Id,
            SessionId: Guid.NewGuid(), // Non-existent session
            Reason: "Test revocation"
        );

        // Act: Attempt to revoke non-existent session
        var response = await Client.PostAsJsonAsync("/api/users/sessions/revoke", command);

        // Assert: Should return NotFound
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Test 7-8: Revoke All Sessions

    [Fact]
    public async Task RevokeAllSessions_WithMultipleActiveSessions_ShouldRevokeAllSessions()
    {
        // Arrange: Create user with multiple active sessions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Create multiple active sessions
        await SeedRefreshTokenAsync(user, deviceType: "Desktop", browser: "Chrome");
        await SeedRefreshTokenAsync(user, deviceType: "Mobile", browser: "Safari");
        await SeedRefreshTokenAsync(user, deviceType: "Tablet", browser: "Firefox");

        var command = new RevokeAllSessionsCommand(
            UserId: user.Id,
            ExceptSessionId: null,
            Reason: "Security precaution - revoking all sessions"
        );

        // Act: Revoke all sessions
        var response = await Client.PostAsJsonAsync("/api/users/sessions/revoke-all", command);

        // Assert: Verify response and database state
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify all sessions were revoked in database
        var allSessions = await DbContext.RefreshTokens
            .Where(rt => rt.UserId == user.Id)
            .ToListAsync();

        allSessions.Should().HaveCount(3);
        allSessions.Should().OnlyContain(s => s.Revoked);
        allSessions.Should().OnlyContain(s => s.RevokedAt.HasValue);
    }

    [Fact]
    public async Task RevokeAllSessions_ForUserWithNoSessions_ShouldReturnNoContent()
    {
        // Arrange: Create user without any sessions
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        var command = new RevokeAllSessionsCommand(
            UserId: user.Id,
            ExceptSessionId: null,
            Reason: "Security precaution"
        );

        // Act: Revoke all sessions
        var response = await Client.PostAsJsonAsync("/api/users/sessions/revoke-all", command);

        // Assert: Should return NoContent even if no sessions exist
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    #endregion

    #region Test 9-10: Session Isolation and Security

    [Fact]
    public async Task GetActiveSessions_ShouldOnlyReturnSessionsForSpecificUser()
    {
        // Arrange: Create two users with their own sessions
        var user1 = await SeedUserAsync(email: "user1@example.com", username: "user1");
        var user2 = await SeedUserAsync(email: "user2@example.com", username: "user2");

        var token1 = await GetAuthTokenAsync(user1.Id);

        // Create sessions for both users
        await SeedRefreshTokenAsync(user1, deviceType: "Desktop", browser: "Chrome");
        await SeedRefreshTokenAsync(user1, deviceType: "Mobile", browser: "Safari");
        await SeedRefreshTokenAsync(user2, deviceType: "Desktop", browser: "Firefox");

        SetAuthorizationHeader(token1);

        // Act: Get active sessions for user1
        var response = await Client.GetAsync($"/api/users/sessions/{user1.Id}/active");

        // Assert: Should only return user1's sessions
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.UserId.Should().Be(user1.Id);
        result.TotalActiveSessions.Should().Be(2);
        result.Sessions.Should().NotContain(s => s.Browser == "Firefox"); // User2's session
    }

    [Fact]
    public async Task SessionMetadata_ShouldContainCorrectDeviceAndLocationInfo()
    {
        // Arrange: Create user with session containing specific metadata
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        await SeedRefreshTokenAsync(
            user,
            deviceType: "Desktop",
            os: "Windows 11 Pro",
            browser: "Chrome 120",
            ipAddress: "203.0.113.45",
            location: "San Francisco, CA, US"
        );

        // Act: Get active sessions
        var response = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");

        // Assert: Verify metadata
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        result.Should().NotBeNull();
        result!.Sessions.Should().ContainSingle();

        var session = result.Sessions.First();
        session.DeviceType.Should().Be("Desktop");
        session.OS.Should().Be("Windows 11 Pro");
        session.Browser.Should().Be("Chrome 120");
        session.IPAddress.Should().Be("203.0.113.45");
        session.Location.Should().Be("San Francisco, CA, US");
    }

    #endregion

    #region Test 11: Complete Session Management Workflow

    [Fact]
    public async Task CompleteSessionManagementWorkflow_ShouldWorkEndToEnd()
    {
        // Arrange: Create user
        var user = await SeedUserAsync(email: "user@example.com", username: "testuser");
        var token = await GetAuthTokenAsync(user.Id);
        SetAuthorizationHeader(token);

        // Step 1: Create multiple sessions
        var session1 = await SeedRefreshTokenAsync(user, deviceType: "Desktop", browser: "Chrome");
        var session2 = await SeedRefreshTokenAsync(user, deviceType: "Mobile", browser: "Safari");
        var session3 = await SeedRefreshTokenAsync(user, deviceType: "Tablet", browser: "Firefox");

        // Step 2: Verify all sessions are active
        var activeSessionsResponse = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");
        activeSessionsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var activeSessions = await activeSessionsResponse.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        activeSessions!.TotalActiveSessions.Should().Be(3);

        // Step 3: Revoke one specific session
        var revokeCommand = new RevokeSessionCommand(user.Id, session1.Id, "Logged out from desktop");
        var revokeResponse = await Client.PostAsJsonAsync("/api/users/sessions/revoke", revokeCommand);
        revokeResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Step 4: Verify only 2 sessions remain active
        var updatedActiveResponse = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");
        var updatedActive = await updatedActiveResponse.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        updatedActive!.TotalActiveSessions.Should().Be(2);

        // Step 5: Check session history shows all 3 sessions (1 revoked, 2 active)
        var historyResponse = await Client.GetAsync($"/api/users/sessions/{user.Id}/history");
        var history = await historyResponse.Content.ReadFromJsonAsync<SessionHistoryResponse>(JsonOptions);
        history!.TotalSessions.Should().Be(3);
        history.Sessions.Count(s => !s.WasRevoked).Should().Be(2);
        history.Sessions.Count(s => s.WasRevoked).Should().Be(1);

        // Step 6: Revoke all remaining sessions
        var revokeAllCommand = new RevokeAllSessionsCommand(user.Id, null, "Security logout");
        var revokeAllResponse = await Client.PostAsJsonAsync("/api/users/sessions/revoke-all", revokeAllCommand);
        revokeAllResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Step 7: Verify no active sessions remain
        var finalActiveResponse = await Client.GetAsync($"/api/users/sessions/{user.Id}/active");
        var finalActive = await finalActiveResponse.Content.ReadFromJsonAsync<ActiveSessionsResponse>(JsonOptions);
        finalActive!.TotalActiveSessions.Should().Be(0);

        // Step 8: Verify history shows all sessions as revoked
        var finalHistoryResponse = await Client.GetAsync($"/api/users/sessions/{user.Id}/history");
        var finalHistory = await finalHistoryResponse.Content.ReadFromJsonAsync<SessionHistoryResponse>(JsonOptions);
        finalHistory!.TotalSessions.Should().Be(3);
        finalHistory.Sessions.Count(s => !s.WasRevoked).Should().Be(0);
        finalHistory.Sessions.Count(s => s.WasRevoked).Should().Be(3);
    }

    #endregion
}
