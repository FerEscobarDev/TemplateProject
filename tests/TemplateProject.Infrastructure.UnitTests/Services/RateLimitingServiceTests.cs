using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Infrastructure.Services;

namespace TemplateProject.Infrastructure.UnitTests.Services;

public class RateLimitingServiceTests
{
    private readonly IMemoryCache _memoryCache;
    private readonly Mock<ILogger<RateLimitingService>> _loggerMock;
    private readonly RateLimitingService _service;

    public RateLimitingServiceTests()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _loggerMock = new Mock<ILogger<RateLimitingService>>();
        _service = new RateLimitingService(_memoryCache, _loggerMock.Object);
    }

    #region Fixed Window Algorithm Tests

    [Fact]
    public async Task CheckRateLimitAsync_FixedWindow_WithinLimit_ShouldAllowRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "test-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.FixedWindow
        };

        // Act
        var result = await _service.CheckRateLimitAsync("test-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeTrue();
        result.Value.RemainingRequests.Should().Be(4); // 5 - 1
    }

    [Fact]
    public async Task CheckRateLimitAsync_FixedWindow_ExceedLimit_ShouldBlockRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "test-policy",
            PermitLimit = 2,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.FixedWindow
        };

        // Act - Make 3 requests (exceeding limit of 2)
        await _service.CheckRateLimitAsync("test-key", policy);
        await _service.CheckRateLimitAsync("test-key", policy);
        var result = await _service.CheckRateLimitAsync("test-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeFalse();
        result.Value.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task CheckRateLimitAsync_FixedWindow_DifferentKeys_ShouldBeIndependent()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "test-policy",
            PermitLimit = 1,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.FixedWindow
        };

        // Act
        var result1 = await _service.CheckRateLimitAsync("key1", policy);
        var result2 = await _service.CheckRateLimitAsync("key2", policy);

        // Assert
        result1.Value.IsAllowed.Should().BeTrue();
        result2.Value.IsAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task CheckRateLimitAsync_FixedWindow_ShouldDecrementRemainingRequests()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "test-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.FixedWindow
        };

        // Act
        var result1 = await _service.CheckRateLimitAsync("test-key", policy);
        var result2 = await _service.CheckRateLimitAsync("test-key", policy);
        var result3 = await _service.CheckRateLimitAsync("test-key", policy);

        // Assert
        result1.Value.RemainingRequests.Should().Be(4);
        result2.Value.RemainingRequests.Should().Be(3);
        result3.Value.RemainingRequests.Should().Be(2);
    }

    #endregion

    #region Sliding Window Algorithm Tests

    [Fact]
    public async Task CheckRateLimitAsync_SlidingWindow_WithinLimit_ShouldAllowRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "sliding-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.SlidingWindow
        };

        // Act
        var result = await _service.CheckRateLimitAsync("sliding-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeTrue();
        result.Value.RemainingRequests.Should().Be(4);
    }

    [Fact]
    public async Task CheckRateLimitAsync_SlidingWindow_ExceedLimit_ShouldBlockRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "sliding-policy",
            PermitLimit = 2,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.SlidingWindow
        };

        // Act - Make 3 requests
        await _service.CheckRateLimitAsync("sliding-key", policy);
        await _service.CheckRateLimitAsync("sliding-key", policy);
        var result = await _service.CheckRateLimitAsync("sliding-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeFalse();
        result.Value.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task CheckRateLimitAsync_SlidingWindow_ShouldTrackRequestTimestamps()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "sliding-policy",
            PermitLimit = 3,
            Window = TimeSpan.FromSeconds(1),
            Algorithm = RateLimitAlgorithm.SlidingWindow
        };

        // Act - Make 3 requests rapidly
        var result1 = await _service.CheckRateLimitAsync("sliding-key", policy);
        var result2 = await _service.CheckRateLimitAsync("sliding-key", policy);
        var result3 = await _service.CheckRateLimitAsync("sliding-key", policy);

        // Assert
        result1.Value.IsAllowed.Should().BeTrue();
        result2.Value.IsAllowed.Should().BeTrue();
        result3.Value.IsAllowed.Should().BeTrue();
    }

    #endregion

    #region Token Bucket Algorithm Tests

    [Fact]
    public async Task CheckRateLimitAsync_TokenBucket_WithinCapacity_ShouldAllowRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "bucket-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.TokenBucket
        };

        // Act
        var result = await _service.CheckRateLimitAsync("bucket-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeTrue();
        result.Value.RemainingRequests.Should().Be(4);
    }

    [Fact]
    public async Task CheckRateLimitAsync_TokenBucket_ExceedCapacity_ShouldBlockRequest()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "bucket-policy",
            PermitLimit = 2,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.TokenBucket
        };

        // Act - Consume all tokens
        await _service.CheckRateLimitAsync("bucket-key", policy);
        await _service.CheckRateLimitAsync("bucket-key", policy);
        var result = await _service.CheckRateLimitAsync("bucket-key", policy);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsAllowed.Should().BeFalse();
        result.Value.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task CheckRateLimitAsync_TokenBucket_ShouldConsumeTokens()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "bucket-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = RateLimitAlgorithm.TokenBucket
        };

        // Act
        var result1 = await _service.CheckRateLimitAsync("bucket-key", policy);
        var result2 = await _service.CheckRateLimitAsync("bucket-key", policy);
        var result3 = await _service.CheckRateLimitAsync("bucket-key", policy);

        // Assert
        result1.Value.RemainingRequests.Should().Be(4);
        result2.Value.RemainingRequests.Should().Be(3);
        result3.Value.RemainingRequests.Should().Be(2);
    }

    #endregion

    #region Unsupported Algorithm Tests

    [Fact]
    public async Task CheckRateLimitAsync_WithUnsupportedAlgorithm_ShouldReturnFailure()
    {
        // Arrange
        var policy = new RateLimitPolicy
        {
            Name = "unsupported-policy",
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            Algorithm = (RateLimitAlgorithm)999 // Invalid algorithm
        };

        // Act
        var result = await _service.CheckRateLimitAsync("test-key", policy);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("RateLimiting.UnsupportedAlgorithm");
    }

    #endregion

    #region Failed Attempts Tests

    [Fact]
    public async Task RecordFailedAttemptAsync_FirstAttempt_ShouldReturnOne()
    {
        // Arrange
        var identifier = "test-user@example.com";

        // Act
        var attempts = await _service.RecordFailedAttemptAsync(identifier);

        // Assert
        attempts.Should().Be(1);
    }

    [Fact]
    public async Task RecordFailedAttemptAsync_MultipleAttempts_ShouldIncrement()
    {
        // Arrange
        var identifier = "test-user@example.com";

        // Act
        var attempt1 = await _service.RecordFailedAttemptAsync(identifier);
        var attempt2 = await _service.RecordFailedAttemptAsync(identifier);
        var attempt3 = await _service.RecordFailedAttemptAsync(identifier);

        // Assert
        attempt1.Should().Be(1);
        attempt2.Should().Be(2);
        attempt3.Should().Be(3);
    }

    [Fact]
    public async Task RecordFailedAttemptAsync_ThreeAttempts_ShouldTriggerLockout()
    {
        // Arrange
        var identifier = "locked-user@example.com";

        // Act - Record 3 failed attempts
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);

        var isLockedOut = await _service.IsLockedOutAsync(identifier);

        // Assert
        isLockedOut.Should().BeTrue();
    }

    [Fact]
    public async Task GetFailedAttemptsAsync_AfterRecording_ShouldReturnCorrectCount()
    {
        // Arrange
        var identifier = "test-user@example.com";
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);

        // Act
        var attempts = await _service.GetFailedAttemptsAsync(identifier);

        // Assert
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task ResetFailedAttemptsAsync_ShouldClearAttempts()
    {
        // Arrange
        var identifier = "test-user@example.com";
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);

        // Act
        await _service.ResetFailedAttemptsAsync(identifier);
        var attempts = await _service.GetFailedAttemptsAsync(identifier);

        // Assert
        attempts.Should().Be(0);
    }

    [Fact]
    public async Task ResetFailedAttemptsAsync_ShouldClearLockout()
    {
        // Arrange
        var identifier = "locked-user@example.com";

        // Record 3 failed attempts to trigger lockout
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);

        // Act
        await _service.ResetFailedAttemptsAsync(identifier);
        var isLockedOut = await _service.IsLockedOutAsync(identifier);

        // Assert
        isLockedOut.Should().BeFalse();
    }

    #endregion

    #region Lockout Tests

    [Fact]
    public async Task IsLockedOutAsync_WithNoLockout_ShouldReturnFalse()
    {
        // Arrange
        var identifier = "test-user@example.com";

        // Act
        var isLockedOut = await _service.IsLockedOutAsync(identifier);

        // Assert
        isLockedOut.Should().BeFalse();
    }

    [Fact]
    public async Task GetLockoutExpirationAsync_WithNoLockout_ShouldReturnNull()
    {
        // Arrange
        var identifier = "test-user@example.com";

        // Act
        var expiration = await _service.GetLockoutExpirationAsync(identifier);

        // Assert
        expiration.Should().BeNull();
    }

    [Fact]
    public async Task GetLockoutExpirationAsync_WithActiveLockout_ShouldReturnExpirationTime()
    {
        // Arrange
        var identifier = "locked-user@example.com";

        // Record 3 failed attempts to trigger lockout
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);
        await _service.RecordFailedAttemptAsync(identifier);

        // Act
        var expiration = await _service.GetLockoutExpirationAsync(identifier);

        // Assert
        expiration.Should().NotBeNull();
        expiration.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task RecordFailedAttemptAsync_ProgressiveLockout_FiveAttempts_ShouldIncreaseDuration()
    {
        // Arrange
        var identifier = "progressive-user@example.com";

        // Act - Record 5 failed attempts (should trigger 15-minute lockout)
        for (int i = 0; i < 5; i++)
        {
            await _service.RecordFailedAttemptAsync(identifier);
        }

        var expiration = await _service.GetLockoutExpirationAsync(identifier);

        // Assert
        expiration.Should().NotBeNull();
        expiration.Should().BeAfter(DateTime.UtcNow.AddMinutes(14)); // Should be ~15 minutes
        expiration.Should().BeBefore(DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task RecordFailedAttemptAsync_ProgressiveLockout_SevenAttempts_ShouldIncreaseDuration()
    {
        // Arrange
        var identifier = "progressive-user2@example.com";

        // Act - Record 7 failed attempts (should trigger 1-hour lockout)
        for (int i = 0; i < 7; i++)
        {
            await _service.RecordFailedAttemptAsync(identifier);
        }

        var expiration = await _service.GetLockoutExpirationAsync(identifier);

        // Assert
        expiration.Should().NotBeNull();
        expiration.Should().BeAfter(DateTime.UtcNow.AddMinutes(59)); // Should be ~1 hour
        expiration.Should().BeBefore(DateTime.UtcNow.AddHours(1).AddMinutes(1));
    }

    [Fact]
    public async Task RecordFailedAttemptAsync_ProgressiveLockout_TenAttempts_ShouldTriggerMaxDuration()
    {
        // Arrange
        var identifier = "progressive-user3@example.com";

        // Act - Record 10 failed attempts (should trigger 24-hour lockout)
        for (int i = 0; i < 10; i++)
        {
            await _service.RecordFailedAttemptAsync(identifier);
        }

        var expiration = await _service.GetLockoutExpirationAsync(identifier);

        // Assert
        expiration.Should().NotBeNull();
        expiration.Should().BeAfter(DateTime.UtcNow.AddHours(23)); // Should be ~24 hours
        expiration.Should().BeBefore(DateTime.UtcNow.AddHours(25));
    }

    #endregion
}
