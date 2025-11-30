using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

public class SessionManagementDomainService
{
    // Configuration constants for suspicious activity detection
    private static readonly TimeSpan MaxSessionDuration = TimeSpan.FromDays(30);
    private static readonly TimeSpan SuspiciousLocationChangeWindow = TimeSpan.FromMinutes(30);
    private static readonly int MaxConcurrentSessions = 5;
    private static readonly TimeSpan MaxInactivityPeriod = TimeSpan.FromDays(7);
    // Note: Geographic distance calculation would be implemented here in a real-world scenario
    // private static readonly double SuspiciousLocationDistanceKm = 1000; // 1000km in 30 minutes is suspicious

    public Result DetectSuspiciousSession(
        RefreshToken currentSession,
        IEnumerable<RefreshToken> userActiveSessions,
        IEnumerable<RefreshToken> userRecentSessions)
    {
        if (currentSession == null)
            return Result.Failure(UserErrors.SessionManagement.InvalidSessionState());

        // Check for session timeout
        var sessionTimeoutResult = ValidateSessionTimeout(currentSession);
        if (sessionTimeoutResult.IsFailure)
            return sessionTimeoutResult;

        // Check for too many concurrent sessions
        var concurrentSessionsResult = ValidateConcurrentSessions(userActiveSessions);
        if (concurrentSessionsResult.IsFailure)
            return concurrentSessionsResult;

        // Check for rapid location changes
        var locationChangeResult = DetectRapidLocationChanges(currentSession, userRecentSessions);
        if (locationChangeResult.IsFailure)
            return locationChangeResult;

        // Check for unusual device patterns
        var devicePatternResult = DetectUnusualDevicePatterns(currentSession, userActiveSessions);
        if (devicePatternResult.IsFailure)
            return devicePatternResult;

        // Check for concurrent sessions from different locations
        var concurrentLocationResult = DetectConcurrentLocationSessions(currentSession, userActiveSessions);
        if (concurrentLocationResult.IsFailure)
            return concurrentLocationResult;

        return Result.Success();
    }

    public Result ValidateDeviceAccess(
        DeviceInfo deviceInfo,
        User user,
        IEnumerable<RefreshToken> userKnownSessions,
        SessionMetadata sessionMetadata)
    {
        if (deviceInfo == null)
            return Result.Failure(UserErrors.DeviceInfo.DeviceTypeEmpty());

        if (user == null)
            return Result.Failure(Error.Problem(
                "Users.SessionManagement.UserRequired",
                "User is required for device access validation."));

        if (sessionMetadata == null)
            return Result.Failure(UserErrors.SessionMetadata.IPAddressEmpty());

        // Check if user account is in good standing
        if (!user.IsActive)
            return Result.Failure(Error.Problem(
                "Users.SessionManagement.InactiveUser", 
                "Cannot validate device access for inactive user."));

        if (!user.EmailConfirmed)
            return Result.Failure(UserErrors.EmailNotConfirmed());

        // Check if device is recognized
        var deviceRecognitionResult = ValidateDeviceRecognition(deviceInfo, userKnownSessions);
        if (deviceRecognitionResult.IsFailure)
        {
            // New device detected - this is not necessarily an error but should be flagged
            // Allow access but mark as requiring additional verification
            return Result.Success(); // In a real implementation, you might return a special result indicating new device
        }

        // Validate session metadata integrity
        var metadataResult = ValidateSessionMetadata(sessionMetadata);
        if (metadataResult.IsFailure)
            return metadataResult;

        // Check for device-specific security policies
        var securityPolicyResult = ValidateDeviceSecurityPolicies(deviceInfo, user);
        if (securityPolicyResult.IsFailure)
            return securityPolicyResult;

        return Result.Success();
    }

    public Result ValidateSessionSecurity(
        RefreshToken session,
        User user,
        IEnumerable<RefreshToken> userActiveSessions)
    {
        if (session == null || user == null)
            return Result.Failure(UserErrors.SessionManagement.InvalidSessionState());

        // Check if session is still valid
        if (!session.CanBeRefreshed())
            return Result.Failure(Error.Problem(
                "Users.SessionManagement.SessionExpired",
                "Session has expired or been revoked."));

        // Check for session inactivity
        if (session.IsSessionStale(MaxInactivityPeriod))
            return Result.Failure(Error.Problem(
                "Users.SessionManagement.SessionStale",
                "Session has been inactive for too long."));

        // Detect suspicious activity
        return DetectSuspiciousSession(session, userActiveSessions, userActiveSessions);
    }

    private Result ValidateSessionTimeout(RefreshToken session)
    {
        if (session.GetSessionDuration() > MaxSessionDuration)
        {
            return Result.Failure(UserErrors.SessionManagement.SessionTimeout());
        }

        return Result.Success();
    }

    private Result ValidateConcurrentSessions(IEnumerable<RefreshToken> activeSessions)
    {
        var activeSessionsList = activeSessions.Where(s => s.IsActive()).ToList();
        
        if (activeSessionsList.Count > MaxConcurrentSessions)
        {
            return Result.Failure(UserErrors.SessionManagement.TooManyConcurrentSessions());
        }

        return Result.Success();
    }

    private Result DetectRapidLocationChanges(RefreshToken currentSession, IEnumerable<RefreshToken> recentSessions)
    {
        var currentLocation = currentSession.SessionMetadata.Location;
        if (string.IsNullOrWhiteSpace(currentLocation))
            return Result.Success(); // Can't detect location changes without location data

        var recentSessionsWithLocation = recentSessions
            .Where(s => !string.IsNullOrWhiteSpace(s.SessionMetadata.Location))
            .Where(s => s.SessionMetadata.CreatedAt > DateTime.UtcNow - SuspiciousLocationChangeWindow)
            .Where(s => s.Id != currentSession.Id)
            .ToList();

        foreach (var recentSession in recentSessionsWithLocation)
        {
            var timeDifference = Math.Abs((currentSession.SessionMetadata.CreatedAt - recentSession.SessionMetadata.CreatedAt).TotalMinutes);
            
            // If locations are different and time difference is within suspicious window
            if (!string.Equals(currentLocation, recentSession.SessionMetadata.Location, StringComparison.OrdinalIgnoreCase) &&
                timeDifference <= SuspiciousLocationChangeWindow.TotalMinutes)
            {
                // In a real implementation, you would calculate actual geographical distance
                // For now, we assume different location strings indicate significant distance
                return Result.Failure(UserErrors.SessionManagement.RapidLocationChange());
            }
        }

        return Result.Success();
    }

    private Result DetectUnusualDevicePatterns(RefreshToken currentSession, IEnumerable<RefreshToken> activeSessions)
    {
        var currentDevice = currentSession.DeviceInfo;
        var activeDevices = activeSessions
            .Where(s => s.IsActive() && s.Id != currentSession.Id)
            .Select(s => s.DeviceInfo)
            .ToList();

        // Check for simultaneous usage of multiple device types
        var distinctDeviceTypes = activeDevices
            .Concat(new[] { currentDevice })
            .Select(d => d.DeviceType)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        // If user is active on more than 3 different device types simultaneously, it might be suspicious
        if (distinctDeviceTypes > 3)
        {
            return Result.Failure(UserErrors.SessionManagement.UnusualDevicePattern());
        }

        return Result.Success();
    }

    private Result DetectConcurrentLocationSessions(RefreshToken currentSession, IEnumerable<RefreshToken> activeSessions)
    {
        var currentLocation = currentSession.SessionMetadata.Location;
        if (string.IsNullOrWhiteSpace(currentLocation))
            return Result.Success();

        var concurrentDifferentLocations = activeSessions
            .Where(s => s.IsActive() && s.Id != currentSession.Id)
            .Where(s => !string.IsNullOrWhiteSpace(s.SessionMetadata.Location))
            .Where(s => !string.Equals(s.SessionMetadata.Location, currentLocation, StringComparison.OrdinalIgnoreCase))
            .Count();

        // If there are active sessions from more than 2 different locations, it's suspicious
        if (concurrentDifferentLocations > 2)
        {
            return Result.Failure(UserErrors.SessionManagement.SuspiciousActivity());
        }

        return Result.Success();
    }

    private Result ValidateDeviceRecognition(DeviceInfo deviceInfo, IEnumerable<RefreshToken> knownSessions)
    {
        // Check if this device has been used before
        var isKnownDevice = knownSessions.Any(s => s.DeviceInfo.Equals(deviceInfo));

        if (!isKnownDevice)
        {
            // New device - not an error, but should trigger additional verification
            return Result.Failure(UserErrors.SessionManagement.DeviceNotRecognized());
        }

        return Result.Success();
    }

    private Result ValidateSessionMetadata(SessionMetadata sessionMetadata)
    {
        // Check for obviously invalid IP addresses or suspicious patterns
        if (sessionMetadata.IPAddress == "127.0.0.1" || sessionMetadata.IPAddress == "::1")
        {
            // Localhost connections might be suspicious in production
            // but could be valid in development - implement based on environment
        }

        // Validate session timing
        if (sessionMetadata.GetInactivityDuration() > MaxInactivityPeriod)
        {
            return Result.Failure(Error.Problem(
                "Users.SessionManagement.SessionInactive",
                "Session has been inactive for too long."));
        }

        return Result.Success();
    }

    private Result ValidateDeviceSecurityPolicies(DeviceInfo deviceInfo, User user)
    {
        // Example security policies - extend based on business requirements
        
        // Policy: Block unknown browsers for admin users
        var adminRoleResult = Role.Create("Admin", "Administrator role");
        if (adminRoleResult.IsSuccess && user.HasRole(adminRoleResult.Value) && deviceInfo.Browser == "Unknown")
        {
            return Result.Failure(UserErrors.SessionManagement.DeviceAccessDenied());
        }

        // Policy: Block mobile devices for certain sensitive operations
        // This would be context-dependent and might be implemented at the application layer
        
        // Policy: Require known devices for users with elevated privileges
        var superAdminRoleResult = Role.Create("SuperAdmin", "Super Administrator role");
        if (superAdminRoleResult.IsSuccess && user.HasRole(superAdminRoleResult.Value) && !deviceInfo.IsKnownDevice())
        {
            return Result.Failure(UserErrors.SessionManagement.DeviceAccessDenied());
        }

        return Result.Success();
    }
}
