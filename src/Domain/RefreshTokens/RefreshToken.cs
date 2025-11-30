using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.RefreshTokens
{
    public sealed class RefreshToken
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public bool Revoked { get; private set; } = false;
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }
    public Guid UserId { get; private set; }
    public User User { get; private set; } = default!;
    
    // New session management properties
    public DeviceInfo DeviceInfo { get; private set; } = default!;
    public SessionMetadata SessionMetadata { get; private set; } = default!;

    // Private constructor for EF Core
    private RefreshToken() { }

    private RefreshToken(
        string tokenHash,
        DateTime expiresAt,
        Guid userId,
        DeviceInfo deviceInfo,
        SessionMetadata sessionMetadata)
    {
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        UserId = userId;
        DeviceInfo = deviceInfo;
        SessionMetadata = sessionMetadata;
        CreatedAt = DateTime.UtcNow;
    }

    public static RefreshToken Create(
        string tokenHash,
        DateTime expiresAt,
        Guid userId,
        DeviceInfo deviceInfo,
        SessionMetadata sessionMetadata)
    {
        return new RefreshToken(tokenHash, expiresAt, userId, deviceInfo, sessionMetadata);
    }

    /// <summary>
    /// Creates a RefreshToken for testing purposes with a User navigation property set.
    /// This method should ONLY be used in unit tests to avoid reflection.
    /// In production code, EF Core sets the User navigation property automatically.
    /// </summary>
    /// <param name="tokenHash">The hashed token value</param>
    /// <param name="expiresAt">Token expiration date</param>
    /// <param name="user">The User entity to associate with this token</param>
    /// <param name="deviceInfo">Device information</param>
    /// <param name="sessionMetadata">Session metadata</param>
    /// <returns>A RefreshToken with User navigation property set</returns>
    public static RefreshToken CreateForTesting(
        string tokenHash,
        DateTime expiresAt,
        User user,
        DeviceInfo deviceInfo,
        SessionMetadata sessionMetadata)
    {
        var token = new RefreshToken(tokenHash, expiresAt, user.Id, deviceInfo, sessionMetadata);
        token.User = user; // Set navigation property for testing
        return token;
    }

    // Business methods
    public bool IsExpired() => DateTime.UtcNow >= ExpiresAt;

    public bool CanBeRefreshed() => !Revoked && !IsExpired();

    public bool IsActive() => !Revoked && !IsExpired();

    public void Revoke(string? reason = null)
    {
        if (Revoked)
            return; // Already revoked

        Revoked = true;
        RevokedAt = DateTime.UtcNow;
        RevokedReason = reason ?? "Manual revocation";
    }

    public void UpdateLastActivity()
    {
        SessionMetadata = SessionMetadata.UpdateLastActivity();
    }

    public bool IsSessionStale(TimeSpan maxInactivity) => 
        SessionMetadata.IsStale(maxInactivity);

    public TimeSpan GetSessionDuration() => 
        SessionMetadata.GetSessionDuration();

    public TimeSpan GetInactivityDuration() => 
        SessionMetadata.GetInactivityDuration();

    public bool IsSameDevice(DeviceInfo otherDevice) => 
        DeviceInfo.Equals(otherDevice);

    public bool IsSameSession(string ipAddress) => 
        SessionMetadata.IPAddress.Equals(ipAddress, StringComparison.OrdinalIgnoreCase);

    public string GetSessionDisplayName() => 
        $"{DeviceInfo.GetDisplayName()} from {SessionMetadata}";
}
}
