using FluentAssertions;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity session management functionality.
/// </summary>
public class UserSessionManagementTests
{
    private User CreateValidUser()
    {
        var user = User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
        user.ConfirmEmail();
        user.ClearDomainEvents();
        return user;
    }

    private DeviceInfo CreateValidDeviceInfo(string deviceType = "Desktop")
    {
        return DeviceInfo.Create(
            deviceType,
            "Windows 10",
            "Chrome 120",
            "Mozilla/5.0").Value;
    }

    private SessionMetadata CreateValidSessionMetadata(string ipAddress = "192.168.1.1")
    {
        return SessionMetadata.Create(ipAddress, "New York, US").Value;
    }

    private RefreshToken CreateValidRefreshToken(Guid userId, DeviceInfo? deviceInfo = null, SessionMetadata? sessionMetadata = null)
    {
        return RefreshToken.Create(
            "token_hash",
            DateTime.UtcNow.AddDays(7),
            userId,
            deviceInfo ?? CreateValidDeviceInfo(),
            sessionMetadata ?? CreateValidSessionMetadata());
    }

    #region RevokeAllSessions Tests

    [Fact]
    public void RevokeAllSessions_WithActiveSessions_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var token1 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"));
        var token2 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"));
        user.AddRefreshToken(token1);
        user.AddRefreshToken(token2);

        // Act
        var result = user.RevokeAllSessions();

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.RefreshTokens.Should().AllSatisfy(t => t.Revoked.Should().BeTrue());
    }

    [Fact]
    public void RevokeAllSessions_WithNoActiveSessions_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.RevokeAllSessions();

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void RevokeAllSessions_WithInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        var token = CreateValidRefreshToken(user.Id);
        user.AddRefreshToken(token);

        // Act
        var result = user.RevokeAllSessions();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Session.InactiveUser");
    }

    [Fact]
    public void RevokeAllSessions_ShouldRaiseDomainEventsForEachSession()
    {
        // Arrange
        var user = CreateValidUser();
        var token1 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"));
        var token2 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"));
        user.AddRefreshToken(token1);
        user.AddRefreshToken(token2);

        // Act
        user.RevokeAllSessions();

        // Assert
        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().HaveCount(2);
        domainEvents.Should().AllBeOfType<UserSessionRevokedDomainEvent>();
    }

    [Fact]
    public void RevokeAllSessions_WithCustomReason_ShouldUseReason()
    {
        // Arrange
        var user = CreateValidUser();
        var token = CreateValidRefreshToken(user.Id);
        user.AddRefreshToken(token);

        // Act
        user.RevokeAllSessions("Security breach detected");

        // Assert
        token.RevokedReason.Should().Be("Security breach detected");
    }

    [Fact]
    public void RevokeAllSessions_WithAlreadyRevokedSessions_ShouldOnlyRevokeActive()
    {
        // Arrange
        var user = CreateValidUser();
        var activeToken = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"));
        var revokedToken = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"));
        revokedToken.Revoke("Already revoked");
        user.AddRefreshToken(activeToken);
        user.AddRefreshToken(revokedToken);

        // Act
        user.RevokeAllSessions();

        // Assert
        var events = user.GetDomainEvents().OfType<UserSessionRevokedDomainEvent>().ToList();
        events.Should().HaveCount(1); // Only one event for the active token
    }

    #endregion

    #region RevokeSessionsExcept Tests

    [Fact]
    public void RevokeSessionsExcept_WithValidDevice_ShouldRevokeOtherSessions()
    {
        // Arrange
        var user = CreateValidUser();
        var desktopDevice = CreateValidDeviceInfo("Desktop");
        var mobileDevice = CreateValidDeviceInfo("Mobile");
        var desktopToken = CreateValidRefreshToken(user.Id, desktopDevice);
        var mobileToken = CreateValidRefreshToken(user.Id, mobileDevice);
        user.AddRefreshToken(desktopToken);
        user.AddRefreshToken(mobileToken);

        // Act
        var result = user.RevokeSessionsExcept(desktopDevice);

        // Assert
        result.IsSuccess.Should().BeTrue();
        desktopToken.Revoked.Should().BeFalse();
        mobileToken.Revoked.Should().BeTrue();
    }

    [Fact]
    public void RevokeSessionsExcept_WithNullDevice_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.RevokeSessionsExcept(null!);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Session.InvalidDevice");
    }

    [Fact]
    public void RevokeSessionsExcept_WithInactiveUser_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.Deactivate();
        var device = CreateValidDeviceInfo();

        // Act
        var result = user.RevokeSessionsExcept(device);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.Session.InactiveUser");
    }

    [Fact]
    public void RevokeSessionsExcept_WithNoOtherSessions_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var device = CreateValidDeviceInfo();
        var token = CreateValidRefreshToken(user.Id, device);
        user.AddRefreshToken(token);

        // Act
        var result = user.RevokeSessionsExcept(device);

        // Assert
        result.IsSuccess.Should().BeTrue();
        token.Revoked.Should().BeFalse();
    }

    [Fact]
    public void RevokeSessionsExcept_ShouldRaiseDomainEventsForRevokedSessions()
    {
        // Arrange
        var user = CreateValidUser();
        var desktopDevice = CreateValidDeviceInfo("Desktop");
        var mobileDevice = CreateValidDeviceInfo("Mobile");
        var tabletDevice = CreateValidDeviceInfo("Tablet");
        user.AddRefreshToken(CreateValidRefreshToken(user.Id, desktopDevice));
        user.AddRefreshToken(CreateValidRefreshToken(user.Id, mobileDevice));
        user.AddRefreshToken(CreateValidRefreshToken(user.Id, tabletDevice));

        // Act
        user.RevokeSessionsExcept(desktopDevice);

        // Assert
        var domainEvents = user.GetDomainEvents().OfType<UserSessionRevokedDomainEvent>().ToList();
        domainEvents.Should().HaveCount(2); // Mobile and Tablet sessions revoked
    }

    #endregion

    #region GetActiveSessions Tests

    [Fact]
    public void GetActiveSessions_WithActiveSessions_ShouldReturnAllActiveSessions()
    {
        // Arrange
        var user = CreateValidUser();
        var token1 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"));
        var token2 = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"));
        user.AddRefreshToken(token1);
        user.AddRefreshToken(token2);

        // Act
        var activeSessions = user.GetActiveSessions();

        // Assert
        activeSessions.Should().HaveCount(2);
        activeSessions.Should().Contain(token1);
        activeSessions.Should().Contain(token2);
    }

    [Fact]
    public void GetActiveSessions_WithNoSessions_ShouldReturnEmptyCollection()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var activeSessions = user.GetActiveSessions();

        // Assert
        activeSessions.Should().BeEmpty();
    }

    [Fact]
    public void GetActiveSessions_WithRevokedSessions_ShouldExcludeRevokedSessions()
    {
        // Arrange
        var user = CreateValidUser();
        var activeToken = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"));
        var revokedToken = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"));
        revokedToken.Revoke("Revoked");
        user.AddRefreshToken(activeToken);
        user.AddRefreshToken(revokedToken);

        // Act
        var activeSessions = user.GetActiveSessions();

        // Assert
        activeSessions.Should().HaveCount(1);
        activeSessions.Should().Contain(activeToken);
        activeSessions.Should().NotContain(revokedToken);
    }

    [Fact]
    public void GetActiveSessions_ShouldReturnSessionsOrderedByLastActivity()
    {
        // Arrange
        var user = CreateValidUser();
        var oldSession = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Desktop"),
            SessionMetadata.Create("192.168.1.1", "New York").Value);

        // Simulate newer session with more recent activity
        Thread.Sleep(10); // Small delay to ensure different timestamps
        var newSession = CreateValidRefreshToken(user.Id, CreateValidDeviceInfo("Mobile"),
            SessionMetadata.Create("192.168.1.2", "Boston").Value);

        user.AddRefreshToken(oldSession);
        user.AddRefreshToken(newSession);

        // Act
        var activeSessions = user.GetActiveSessions().ToList();

        // Assert
        activeSessions.Should().HaveCount(2);
        activeSessions[0].SessionMetadata.LastActivity.Should().BeOnOrAfter(activeSessions[1].SessionMetadata.LastActivity);
    }

    [Fact]
    public void GetActiveSessions_ShouldReturnReadOnlyCollection()
    {
        // Arrange
        var user = CreateValidUser();
        var token = CreateValidRefreshToken(user.Id);
        user.AddRefreshToken(token);

        // Act
        var activeSessions = user.GetActiveSessions();

        // Assert
        activeSessions.Should().BeAssignableTo<IReadOnlyCollection<RefreshToken>>();
    }

    #endregion

    #region HasActiveSession Tests

    [Fact]
    public void HasActiveSession_WithMatchingDevice_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        var device = CreateValidDeviceInfo("Desktop");
        var token = CreateValidRefreshToken(user.Id, device);
        user.AddRefreshToken(token);

        // Act & Assert
        user.HasActiveSession(device).Should().BeTrue();
    }

    [Fact]
    public void HasActiveSession_WithNonMatchingDevice_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var desktopDevice = CreateValidDeviceInfo("Desktop");
        var mobileDevice = CreateValidDeviceInfo("Mobile");
        var token = CreateValidRefreshToken(user.Id, desktopDevice);
        user.AddRefreshToken(token);

        // Act & Assert
        user.HasActiveSession(mobileDevice).Should().BeFalse();
    }

    [Fact]
    public void HasActiveSession_WithNullDevice_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.HasActiveSession(null!).Should().BeFalse();
    }

    [Fact]
    public void HasActiveSession_WithRevokedSession_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        var device = CreateValidDeviceInfo();
        var token = CreateValidRefreshToken(user.Id, device);
        token.Revoke("Revoked");
        user.AddRefreshToken(token);

        // Act & Assert
        user.HasActiveSession(device).Should().BeFalse();
    }

    #endregion

    #region AddRefreshToken and RemoveRefreshToken Tests

    [Fact]
    public void AddRefreshToken_WithValidToken_ShouldAddToCollection()
    {
        // Arrange
        var user = CreateValidUser();
        var token = CreateValidRefreshToken(user.Id);

        // Act
        user.AddRefreshToken(token);

        // Assert
        user.RefreshTokens.Should().Contain(token);
    }

    [Fact]
    public void RemoveRefreshToken_WithExistingToken_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        var token = CreateValidRefreshToken(user.Id);
        user.AddRefreshToken(token);

        // Act
        var result = user.RemoveRefreshToken(token.Id);

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.RefreshTokens.Should().NotContain(token);
    }

    [Fact]
    public void RemoveRefreshToken_WithNonExistingToken_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        var result = user.RemoveRefreshToken(Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("RefreshToken.NotFound");
    }

    #endregion

    #region RecordAccountLockout Tests

    [Fact]
    public void RecordAccountLockout_ShouldRaiseDomainEvent()
    {
        // Arrange
        var user = CreateValidUser();
        var reason = "Too many failed login attempts";
        var ipAddress = "192.168.1.100";
        var lockedUntil = DateTime.UtcNow.AddMinutes(30);
        var failedAttempts = 5;

        // Act
        user.RecordAccountLockout(reason, ipAddress, lockedUntil, failedAttempts);

        // Assert
        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().HaveCount(1);

        var lockoutEvent = domainEvents.First() as UserAccountLockedDomainEvent;
        lockoutEvent.Should().NotBeNull();
        lockoutEvent!.UserId.Should().Be(user.Id);
        lockoutEvent.Reason.Should().Be(reason);
        lockoutEvent.IPAddress.Should().Be(ipAddress);
        lockoutEvent.LockedUntil.Should().Be(lockedUntil);
        lockoutEvent.FailedAttempts.Should().Be(failedAttempts);
    }

    #endregion

    #region Session Management Workflow Tests

    [Fact]
    public void SessionManagementWorkflow_CompleteFlow_ShouldWork()
    {
        // Arrange
        var user = CreateValidUser();
        var desktopDevice = CreateValidDeviceInfo("Desktop");
        var mobileDevice = CreateValidDeviceInfo("Mobile");
        var tabletDevice = CreateValidDeviceInfo("Tablet");

        // Act & Assert - Add sessions
        var desktopToken = CreateValidRefreshToken(user.Id, desktopDevice);
        var mobileToken = CreateValidRefreshToken(user.Id, mobileDevice);
        var tabletToken = CreateValidRefreshToken(user.Id, tabletDevice);
        user.AddRefreshToken(desktopToken);
        user.AddRefreshToken(mobileToken);
        user.AddRefreshToken(tabletToken);

        user.GetActiveSessions().Should().HaveCount(3);
        user.HasActiveSession(desktopDevice).Should().BeTrue();
        user.HasActiveSession(mobileDevice).Should().BeTrue();
        user.HasActiveSession(tabletDevice).Should().BeTrue();

        // Act & Assert - Revoke sessions except desktop
        user.RevokeSessionsExcept(desktopDevice);
        user.GetActiveSessions().Should().HaveCount(1);
        user.HasActiveSession(desktopDevice).Should().BeTrue();
        user.HasActiveSession(mobileDevice).Should().BeFalse();
        user.HasActiveSession(tabletDevice).Should().BeFalse();

        // Act & Assert - Add new mobile session
        var newMobileToken = CreateValidRefreshToken(user.Id, mobileDevice);
        user.AddRefreshToken(newMobileToken);
        user.GetActiveSessions().Should().HaveCount(2);

        // Act & Assert - Revoke all sessions
        user.RevokeAllSessions("User requested");
        user.GetActiveSessions().Should().BeEmpty();
    }

    #endregion
}
