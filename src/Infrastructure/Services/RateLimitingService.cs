using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Infrastructure.Services;

/// <summary>
/// Implementation of rate limiting service supporting multiple algorithms.
/// Uses in-memory cache for storage (can be extended to Redis for distributed scenarios).
/// </summary>
public class RateLimitingService : IRateLimitingService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitingService> _logger;
    private const string FailedAttemptsPrefix = "failed_attempts:";
    private const string LockoutPrefix = "lockout:";
    private const string RateLimitPrefix = "ratelimit:";

    // Progressive lockout configuration
    private static readonly Dictionary<int, TimeSpan> LockoutDurations = new()
    {
        { 3, TimeSpan.FromMinutes(5) },    // 3 failed attempts: 5 minutes
        { 5, TimeSpan.FromMinutes(15) },   // 5 failed attempts: 15 minutes
        { 7, TimeSpan.FromHours(1) },      // 7 failed attempts: 1 hour
        { 10, TimeSpan.FromHours(24) }     // 10+ failed attempts: 24 hours
    };

    public RateLimitingService(
        IMemoryCache cache,
        ILogger<RateLimitingService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<Result<RateLimitResult>> CheckRateLimitAsync(
        string key,
        RateLimitPolicy policy,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cacheKey = $"{RateLimitPrefix}{policy.Name}:{key}";

            return policy.Algorithm switch
            {
                RateLimitAlgorithm.FixedWindow => await CheckFixedWindowAsync(cacheKey, policy, cancellationToken),
                RateLimitAlgorithm.SlidingWindow => await CheckSlidingWindowAsync(cacheKey, policy, cancellationToken),
                RateLimitAlgorithm.TokenBucket => await CheckTokenBucketAsync(cacheKey, policy, cancellationToken),
                _ => Result.Failure<RateLimitResult>(Error.Failure(
                    "RateLimiting.UnsupportedAlgorithm",
                    $"Algorithm {policy.Algorithm} is not supported"))
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking rate limit for key: {Key}", key);
            // Fail open - allow request if rate limiting fails
            return Result.Success(RateLimitResult.Allowed(policy.PermitLimit));
        }
    }

    public async Task<int> RecordFailedAttemptAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // For async consistency

        var key = $"{FailedAttemptsPrefix}{identifier}";
        var attempts = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return 0;
        });

        attempts++;
        _cache.Set(key, attempts, TimeSpan.FromHours(1));

        // Apply progressive lockout
        var lockoutDuration = GetLockoutDuration(attempts);
        if (lockoutDuration.HasValue)
        {
            var lockoutKey = $"{LockoutPrefix}{identifier}";
            var lockoutExpiration = DateTime.UtcNow.Add(lockoutDuration.Value);
            _cache.Set(lockoutKey, lockoutExpiration, lockoutDuration.Value);

            _logger.LogWarning(
                "Account locked for {Identifier}. Attempts: {Attempts}, Locked until: {LockoutExpiration}",
                identifier, attempts, lockoutExpiration);
        }

        _logger.LogInformation(
            "Failed attempt recorded for {Identifier}. Total attempts: {Attempts}",
            identifier, attempts);

        return attempts;
    }

    public async Task ResetFailedAttemptsAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // For async consistency

        var attemptsKey = $"{FailedAttemptsPrefix}{identifier}";
        var lockoutKey = $"{LockoutPrefix}{identifier}";

        _cache.Remove(attemptsKey);
        _cache.Remove(lockoutKey);

        _logger.LogInformation("Failed attempts reset for {Identifier}", identifier);
    }

    public async Task<int> GetFailedAttemptsAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // For async consistency

        var key = $"{FailedAttemptsPrefix}{identifier}";
        return _cache.Get<int>(key);
    }

    public async Task<bool> IsLockedOutAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // For async consistency

        var key = $"{LockoutPrefix}{identifier}";
        var lockoutExpiration = _cache.Get<DateTime?>(key);

        return lockoutExpiration.HasValue && lockoutExpiration.Value > DateTime.UtcNow;
    }

    public async Task<DateTime?> GetLockoutExpirationAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask; // For async consistency

        var key = $"{LockoutPrefix}{identifier}";
        var lockoutExpiration = _cache.Get<DateTime?>(key);

        if (lockoutExpiration.HasValue && lockoutExpiration.Value > DateTime.UtcNow)
        {
            return lockoutExpiration.Value;
        }

        return null;
    }

    #region Private Algorithm Implementations

    private Task<Result<RateLimitResult>> CheckFixedWindowAsync(
        string cacheKey,
        RateLimitPolicy policy,
        CancellationToken cancellationToken)
    {
        var counter = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = policy.Window;
            return new RateLimitCounter
            {
                Count = 0,
                WindowStart = DateTime.UtcNow
            };
        }) ?? new RateLimitCounter { Count = 0, WindowStart = DateTime.UtcNow };

        counter.Count++;
        _cache.Set(cacheKey, counter, policy.Window);

        if (counter.Count > policy.PermitLimit)
        {
            var retryAfter = counter.WindowStart.Add(policy.Window);
            var result = RateLimitResult.Blocked(
                retryAfter,
                $"Fixed window rate limit exceeded. Retry after {retryAfter:yyyy-MM-dd HH:mm:ss} UTC");

            _logger.LogWarning(
                "Rate limit exceeded for key: {Key}. Count: {Count}, Limit: {Limit}",
                cacheKey, counter.Count, policy.PermitLimit);

            return Task.FromResult(Result.Success(result));
        }

        var remaining = policy.PermitLimit - counter.Count;
        return Task.FromResult(Result.Success(RateLimitResult.Allowed(remaining)));
    }

    private Task<Result<RateLimitResult>> CheckSlidingWindowAsync(
        string cacheKey,
        RateLimitPolicy policy,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var windowStart = now.Subtract(policy.Window);

        var requests = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = policy.Window;
            return new List<DateTime>();
        }) ?? new List<DateTime>();

        // Remove requests outside the sliding window
        requests.RemoveAll(r => r < windowStart);

        if (requests.Count >= policy.PermitLimit)
        {
            var oldestRequest = requests.Min();
            var retryAfter = oldestRequest.Add(policy.Window);
            var result = RateLimitResult.Blocked(
                retryAfter,
                $"Sliding window rate limit exceeded. Retry after {retryAfter:yyyy-MM-dd HH:mm:ss} UTC");

            _logger.LogWarning(
                "Sliding window rate limit exceeded for key: {Key}. Count: {Count}, Limit: {Limit}",
                cacheKey, requests.Count, policy.PermitLimit);

            return Task.FromResult(Result.Success(result));
        }

        // Add current request
        requests.Add(now);
        _cache.Set(cacheKey, requests, policy.Window);

        var remaining = policy.PermitLimit - requests.Count;
        return Task.FromResult(Result.Success(RateLimitResult.Allowed(remaining)));
    }

    private Task<Result<RateLimitResult>> CheckTokenBucketAsync(
        string cacheKey,
        RateLimitPolicy policy,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var bucket = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.SlidingExpiration = policy.Window;
            return new TokenBucket
            {
                Tokens = policy.PermitLimit,
                LastRefill = now,
                Capacity = policy.PermitLimit
            };
        }) ?? new TokenBucket { Tokens = policy.PermitLimit, LastRefill = now, Capacity = policy.PermitLimit };

        // Refill tokens based on elapsed time
        var elapsed = now - bucket.LastRefill;
        var tokensToAdd = (int)(elapsed.TotalSeconds * (bucket.Capacity / policy.Window.TotalSeconds));

        if (tokensToAdd > 0)
        {
            bucket.Tokens = Math.Min(bucket.Capacity, bucket.Tokens + tokensToAdd);
            bucket.LastRefill = now;
        }

        if (bucket.Tokens <= 0)
        {
            var secondsUntilRefill = policy.Window.TotalSeconds / bucket.Capacity;
            var retryAfter = now.AddSeconds(secondsUntilRefill);
            var result = RateLimitResult.Blocked(
                retryAfter,
                $"Token bucket depleted. Retry after {retryAfter:yyyy-MM-dd HH:mm:ss} UTC");

            _logger.LogWarning(
                "Token bucket depleted for key: {Key}. Tokens: {Tokens}",
                cacheKey, bucket.Tokens);

            return Task.FromResult(Result.Success(result));
        }

        // Consume one token
        bucket.Tokens--;
        _cache.Set(cacheKey, bucket, new MemoryCacheEntryOptions
        {
            SlidingExpiration = policy.Window
        });

        return Task.FromResult(Result.Success(RateLimitResult.Allowed(bucket.Tokens)));
    }

    private static TimeSpan? GetLockoutDuration(int attempts)
    {
        foreach (var threshold in LockoutDurations.OrderByDescending(x => x.Key))
        {
            if (attempts >= threshold.Key)
            {
                return threshold.Value;
            }
        }

        return null;
    }

    #endregion

    #region Private Classes

    private class RateLimitCounter
    {
        public int Count { get; set; }
        public DateTime WindowStart { get; set; }
    }

    private class TokenBucket
    {
        public int Tokens { get; set; }
        public DateTime LastRefill { get; set; }
        public int Capacity { get; set; }
    }

    #endregion
}
