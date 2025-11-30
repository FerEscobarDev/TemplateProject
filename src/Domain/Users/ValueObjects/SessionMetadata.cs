using System.Net;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class SessionMetadata : ValueObject
{
    public string IPAddress { get; private set; } = default!;
    public string? Location { get; private set; }
    public DateTime LastActivity { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Parameterless constructor for EF Core
    private SessionMetadata()
    {
    }

    private SessionMetadata(string ipAddress, string? location, DateTime lastActivity, DateTime createdAt)
    {
        IPAddress = ipAddress;
        Location = location;
        LastActivity = lastActivity;
        CreatedAt = createdAt;
    }

    public static Result<SessionMetadata> Create(string? ipAddress, string? location = null, DateTime? lastActivity = null, DateTime? createdAt = null)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
            return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.IPAddressEmpty());

        ipAddress = ipAddress.Trim();

        // Validate IP address format
        if (!IsValidIPAddress(ipAddress))
            return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.IPAddressInvalid());

        if (!string.IsNullOrWhiteSpace(location))
        {
            location = location.Trim();
            if (location.Length > 200)
                return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.LocationTooLong());
        }

        var now = DateTime.UtcNow;
        var sessionCreatedAt = createdAt ?? now;
        var sessionLastActivity = lastActivity ?? now;

        // Validate dates
        if (sessionCreatedAt > now.AddMinutes(1)) // Allow small clock skew
            return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.CreatedAtInFuture());

        if (sessionLastActivity < sessionCreatedAt)
            return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.LastActivityBeforeCreation());

        if (sessionLastActivity > now.AddMinutes(1)) // Allow small clock skew
            return Result.Failure<SessionMetadata>(UserErrors.SessionMetadata.LastActivityInFuture());

        return Result.Success(new SessionMetadata(ipAddress, location, sessionLastActivity, sessionCreatedAt));
    }

    public static SessionMetadata CreateNew(string ipAddress, string? location = null)
    {
        var now = DateTime.UtcNow;
        return new SessionMetadata(ipAddress, location, now, now);
    }

    public SessionMetadata UpdateLastActivity(DateTime? lastActivity = null)
    {
        var newLastActivity = lastActivity ?? DateTime.UtcNow;
        return new SessionMetadata(IPAddress, Location, newLastActivity, CreatedAt);
    }

    public bool IsStale(TimeSpan maxInactivity) =>
        DateTime.UtcNow - LastActivity > maxInactivity;

    public TimeSpan GetSessionDuration() =>
        LastActivity - CreatedAt;

    public TimeSpan GetInactivityDuration() =>
        DateTime.UtcNow - LastActivity;

    private static bool IsValidIPAddress(string ipAddress)
    {
        return System.Net.IPAddress.TryParse(ipAddress, out _);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return IPAddress;
        yield return Location;
        yield return LastActivity;
        yield return CreatedAt;
    }

    public override string ToString() => 
        $"Session from {IPAddress}" + (Location != null ? $" ({Location})" : "");
}
