using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Infrastructure.Middleware;

/// <summary>
/// Middleware for rate limiting requests based on IP address and/or User identity.
/// Supports configurable policies for different endpoint types.
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly Dictionary<string, RateLimitPolicy> _policies;

    public RateLimitingMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        _policies = LoadPoliciesFromConfiguration(configuration);
    }

    public async Task InvokeAsync(
        HttpContext context,
        IRateLimitingService rateLimitingService)
    {
        var endpoint = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;
        var policy = GetPolicyForEndpoint(endpoint);

        if (policy == null)
        {
            // No rate limiting policy for this endpoint
            await _next(context);
            return;
        }

        // Determine the rate limiting key (IP-based or User-based)
        var key = GetRateLimitKey(context, policy);

        // Check rate limit
        var rateLimitResult = await rateLimitingService.CheckRateLimitAsync(key, policy);

        if (!rateLimitResult.IsSuccess)
        {
            _logger.LogError("Rate limiting check failed: {Error}", rateLimitResult.Error.Description);
            await _next(context);
            return;
        }

        if (!rateLimitResult.Value.IsAllowed)
        {
            // Rate limit exceeded
            await HandleRateLimitExceeded(context, rateLimitResult.Value, key);
            return;
        }

        // Add rate limit headers
        AddRateLimitHeaders(context, rateLimitResult.Value);

        await _next(context);
    }

    private string GetRateLimitKey(HttpContext context, RateLimitPolicy policy)
    {
        // For user-based rate limiting, use User ID if authenticated
        if (policy.Name.Contains("user", StringComparison.OrdinalIgnoreCase) &&
            context.User?.Identity?.IsAuthenticated == true)
        {
            var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                return $"user:{userId}";
            }
        }

        // Default to IP-based rate limiting
        var ipAddress = GetClientIpAddress(context);
        return $"ip:{ipAddress}";
    }

    private string GetClientIpAddress(HttpContext context)
    {
        // Check for forwarded IP (when behind proxy/load balancer)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (ips.Length > 0)
            {
                return ips[0].Trim();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private RateLimitPolicy? GetPolicyForEndpoint(string endpoint)
    {
        // Exact match first
        if (_policies.TryGetValue(endpoint, out var policy))
        {
            return policy;
        }

        // Pattern matching for endpoint groups
        if (endpoint.Contains("/api/auth/login"))
            return _policies.GetValueOrDefault("auth:login");

        if (endpoint.Contains("/api/auth/register"))
            return _policies.GetValueOrDefault("auth:register");

        if (endpoint.Contains("/api/auth/refresh"))
            return _policies.GetValueOrDefault("auth:refresh");

        if (endpoint.Contains("/api/auth/"))
            return _policies.GetValueOrDefault("auth:general");

        if (endpoint.Contains("/api/"))
            return _policies.GetValueOrDefault("api:general");

        return null;
    }

    private async Task HandleRateLimitExceeded(
        HttpContext context,
        RateLimitResult result,
        string key)
    {
        _logger.LogWarning(
            "Rate limit exceeded for {Key}. Reason: {Reason}",
            key, result.Reason);

        // Set response headers
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.ContentType = "application/json";

        if (result.RetryAfter.HasValue)
        {
            var retryAfterSeconds = (int)(result.RetryAfter.Value - DateTime.UtcNow).TotalSeconds;
            context.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
        }

        var response = new
        {
            error = "RateLimitExceeded",
            message = result.Reason ?? "Too many requests. Please try again later.",
            retryAfter = result.RetryAfter?.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")
        };

        await context.Response.WriteAsJsonAsync(response);

        // Raise suspicious activity event for excessive rate limiting violations
        if (ShouldRaiseSuspiciousActivityEvent(key))
        {
            await RaiseSuspiciousActivityEventAsync(context, key);
        }
    }

    private void AddRateLimitHeaders(HttpContext context, RateLimitResult result)
    {
        context.Response.Headers["X-RateLimit-Remaining"] = result.RemainingRequests.ToString();
    }

    private bool ShouldRaiseSuspiciousActivityEvent(string key)
    {
        // Logic to determine if activity is suspicious
        // For now, we'll return false to avoid spamming events
        // In production, implement proper threshold tracking
        return false;
    }

    private Task RaiseSuspiciousActivityEventAsync(HttpContext context, string key)
    {
        // In a real implementation, you would dispatch a domain event here
        // This would require access to IDomainEventDispatcher
        // For now, just log the suspicious activity

        _logger.LogWarning(
            "Suspicious activity detected: Excessive rate limit violations for {Key}",
            key);

        return Task.CompletedTask;
    }

    private Dictionary<string, RateLimitPolicy> LoadPoliciesFromConfiguration(IConfiguration configuration)
    {
        var policies = new Dictionary<string, RateLimitPolicy>();

        var rateLimitSection = configuration.GetSection("RateLimiting:Policies");
        if (!rateLimitSection.Exists())
        {
            // Return default policies if configuration is not found
            return GetDefaultPolicies();
        }

        foreach (var policySection in rateLimitSection.GetChildren())
        {
            var name = policySection.Key;
            var algorithm = Enum.Parse<RateLimitAlgorithm>(
                policySection["Algorithm"] ?? "FixedWindow");
            var permitLimit = int.Parse(policySection["PermitLimit"] ?? "100");
            var windowSeconds = int.Parse(policySection["WindowSeconds"] ?? "60");

            policies[name] = new RateLimitPolicy
            {
                Name = name,
                Algorithm = algorithm,
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds)
            };
        }

        return policies.Count > 0 ? policies : GetDefaultPolicies();
    }

    private Dictionary<string, RateLimitPolicy> GetDefaultPolicies()
    {
        return new Dictionary<string, RateLimitPolicy>
        {
            ["auth:login"] = new RateLimitPolicy
            {
                Name = "auth:login",
                Algorithm = RateLimitAlgorithm.SlidingWindow,
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5)
            },
            ["auth:register"] = new RateLimitPolicy
            {
                Name = "auth:register",
                Algorithm = RateLimitAlgorithm.FixedWindow,
                PermitLimit = 3,
                Window = TimeSpan.FromHours(1)
            },
            ["auth:refresh"] = new RateLimitPolicy
            {
                Name = "auth:refresh",
                Algorithm = RateLimitAlgorithm.TokenBucket,
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            },
            ["auth:general"] = new RateLimitPolicy
            {
                Name = "auth:general",
                Algorithm = RateLimitAlgorithm.SlidingWindow,
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1)
            },
            ["api:general"] = new RateLimitPolicy
            {
                Name = "api:general",
                Algorithm = RateLimitAlgorithm.TokenBucket,
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1)
            }
        };
    }
}
