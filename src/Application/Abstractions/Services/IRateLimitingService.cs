using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Services;

/// <summary>
/// Service for implementing rate limiting with multiple algorithms and storage backends.
/// Supports both IP-based and User-based rate limiting strategies.
/// </summary>
public interface IRateLimitingService
{
    /// <summary>
    /// Checks if a request is allowed based on the rate limit policy.
    /// </summary>
    /// <param name="key">The unique key for rate limiting (IP address or User ID)</param>
    /// <param name="policy">The rate limiting policy to apply</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result indicating if the request is allowed, with retry-after information if blocked</returns>
    Task<Result<RateLimitResult>> CheckRateLimitAsync(
        string key,
        RateLimitPolicy policy,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a failed authentication attempt for progressive penalty enforcement.
    /// </summary>
    /// <param name="identifier">The identifier (email, username, or IP)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of failed attempts in the current window</returns>
    Task<int> RecordFailedAttemptAsync(
        string identifier,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets failed attempts for an identifier (called on successful authentication).
    /// </summary>
    /// <param name="identifier">The identifier to reset</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task ResetFailedAttemptsAsync(
        string identifier,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the current failed attempt count for an identifier.
    /// </summary>
    /// <param name="identifier">The identifier to check</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of failed attempts</returns>
    Task<int> GetFailedAttemptsAsync(
        string identifier,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an identifier is currently locked out.
    /// </summary>
    /// <param name="identifier">The identifier to check</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if locked out, false otherwise</returns>
    Task<bool> IsLockedOutAsync(
        string identifier,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the lockout expiration time for an identifier.
    /// </summary>
    /// <param name="identifier">The identifier to check</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Lockout expiration time, null if not locked out</returns>
    Task<DateTime?> GetLockoutExpirationAsync(
        string identifier,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of a rate limit check
/// </summary>
public sealed class RateLimitResult
{
    public bool IsAllowed { get; init; }
    public int RemainingRequests { get; init; }
    public DateTime? RetryAfter { get; init; }
    public string? Reason { get; init; }

    public static RateLimitResult Allowed(int remainingRequests) =>
        new() { IsAllowed = true, RemainingRequests = remainingRequests };

    public static RateLimitResult Blocked(DateTime retryAfter, string reason) =>
        new() { IsAllowed = false, RemainingRequests = 0, RetryAfter = retryAfter, Reason = reason };
}

/// <summary>
/// Rate limiting policy configuration
/// </summary>
public sealed class RateLimitPolicy
{
    public required string Name { get; init; }
    public required RateLimitAlgorithm Algorithm { get; init; }
    public required int PermitLimit { get; init; }
    public required TimeSpan Window { get; init; }
    public int? QueueLimit { get; init; }
}

/// <summary>
/// Rate limiting algorithms
/// </summary>
public enum RateLimitAlgorithm
{
    /// <summary>
    /// Fixed window counter - resets at fixed intervals
    /// </summary>
    FixedWindow,

    /// <summary>
    /// Sliding window counter - more accurate, prevents burst at window boundaries
    /// </summary>
    SlidingWindow,

    /// <summary>
    /// Token bucket - allows bursts up to bucket capacity
    /// </summary>
    TokenBucket
}
