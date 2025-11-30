using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Infrastructure.Services;

namespace TemplateProject.Infrastructure.UnitTests.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _service;
    private readonly IConfiguration _configuration;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public JwtTokenServiceTests()
    {
        // Create test configuration
        var configurationDict = new Dictionary<string, string>
        {
            ["JwtSettings:SecretKey"] = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456789",
            ["JwtSettings:Issuer"] = "TemplateProjectTestIssuer",
            ["JwtSettings:Audience"] = "TemplateProjectTestAudience",
            ["JwtSettings:AccessTokenExpirationMinutes"] = "30",
            ["JwtSettings:ConfirmEmailTokenExpirationMinutes"] = "15",
            ["JwtSettings:ResetPasswordTokenExpirationMinutes"] = "10"
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationDict!)
            .Build();

        _service = new JwtTokenService(_configuration);
        _tokenHandler = new JwtSecurityTokenHandler();
    }

    #region GenerateAccessToken Tests

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldReturnValidJwtToken()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);

        // Assert
        token.Should().NotBeNullOrEmpty();
        _tokenHandler.CanReadToken(token).Should().BeTrue();
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldIncludeUserIdClaim()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        userIdClaim.Should().NotBeNull();
        userIdClaim!.Value.Should().Be(user.Id.ToString());
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldIncludeUserNameClaim()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        var userNameClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name);
        userNameClaim.Should().NotBeNull();
        userNameClaim!.Value.Should().Be(user.UserName.Value);
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldIncludeEmailClaim()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email);
        emailClaim.Should().NotBeNull();
        emailClaim!.Value.Should().Be(user.Email.Value);
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldSetCorrectIssuerAndAudience()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        jwtToken.Issuer.Should().Be("TemplateProjectTestIssuer");
        jwtToken.Audiences.Should().Contain("TemplateProjectTestAudience");
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldSetExpirationTime()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateAccessToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        jwtToken.ValidTo.Should().BeAfter(DateTime.UtcNow);
        jwtToken.ValidTo.Should().BeBefore(DateTime.UtcNow.AddMinutes(31)); // 30 minutes + 1 minute buffer
    }

    #endregion

    #region GenerateEmailConfirmationToken Tests

    [Fact]
    public void GenerateEmailConfirmationToken_WithValidUser_ShouldReturnValidJwtToken()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateEmailConfirmationToken(user);

        // Assert
        token.Should().NotBeNullOrEmpty();
        _tokenHandler.CanReadToken(token).Should().BeTrue();
    }

    [Fact]
    public void GenerateEmailConfirmationToken_WithValidUser_ShouldIncludeUserIdClaim()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateEmailConfirmationToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        userIdClaim.Should().NotBeNull();
        userIdClaim!.Value.Should().Be(user.Id.ToString());
    }

    [Fact]
    public void GenerateEmailConfirmationToken_WithValidUser_ShouldSetCorrectExpiration()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        // Act
        var token = _service.GenerateEmailConfirmationToken(user);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        jwtToken.ValidTo.Should().BeAfter(DateTime.UtcNow);
        jwtToken.ValidTo.Should().BeBefore(DateTime.UtcNow.AddMinutes(16)); // 15 minutes + 1 minute buffer
    }

    #endregion

    #region GeneratePasswordResetToken Tests

    [Fact]
    public void GeneratePasswordResetToken_WithValidUserId_ShouldReturnValidJwtToken()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _service.GeneratePasswordResetToken(userId);

        // Assert
        token.Should().NotBeNullOrEmpty();
        _tokenHandler.CanReadToken(token).Should().BeTrue();
    }

    [Fact]
    public void GeneratePasswordResetToken_WithValidUserId_ShouldIncludeUserIdClaim()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _service.GeneratePasswordResetToken(userId);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
        userIdClaim.Should().NotBeNull();
        userIdClaim!.Value.Should().Be(userId.ToString());
    }

    [Fact]
    public void GeneratePasswordResetToken_WithValidUserId_ShouldSetCorrectExpiration()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _service.GeneratePasswordResetToken(userId);
        var jwtToken = _tokenHandler.ReadJwtToken(token);

        // Assert
        jwtToken.ValidTo.Should().BeAfter(DateTime.UtcNow);
        jwtToken.ValidTo.Should().BeBefore(DateTime.UtcNow.AddMinutes(11)); // 10 minutes + 1 minute buffer
    }

    #endregion

    #region ValidateToken Tests

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnSuccess()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;
        var token = _service.GenerateAccessToken(user);

        // Act
        var result = _service.ValidateToken(token);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnClaimsPrincipal()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;
        var token = _service.GenerateAccessToken(user);

        // Act
        var result = _service.ValidateToken(token);

        // Assert
        result.Value.Should().BeOfType<ClaimsPrincipal>();
        result.Value.FindFirst(ClaimTypes.NameIdentifier)!.Value.Should().Be(user.Id.ToString());
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnFailure()
    {
        // Arrange
        var invalidToken = "invalid.token.string";

        // Act
        var result = _service.ValidateToken(invalidToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.InvalidToken");
    }

    [Fact]
    public void ValidateToken_WithExpiredToken_ShouldReturnFailure()
    {
        // Arrange - Create a token that's already expired
        var configWithExpired = new Dictionary<string, string>
        {
            ["JwtSettings:SecretKey"] = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456789",
            ["JwtSettings:Issuer"] = "TemplateProjectTestIssuer",
            ["JwtSettings:Audience"] = "TemplateProjectTestAudience",
            ["JwtSettings:AccessTokenExpirationMinutes"] = "-1" // Expired immediately
        };

        var expiredConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(configWithExpired!)
            .Build();

        var expiredService = new JwtTokenService(expiredConfig);

        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var expiredToken = expiredService.GenerateAccessToken(user);

        // Act
        var result = expiredService.ValidateToken(expiredToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.TokenExpired");
    }

    [Fact]
    public void ValidateToken_WithTokenFromDifferentService_ShouldReturnFailure()
    {
        // Arrange - Create a token with different secret key
        var differentConfigDict = new Dictionary<string, string>
        {
            ["JwtSettings:SecretKey"] = "DifferentSecretKeyThatIsAlsoVerySecureForTestingOnly12345",
            ["JwtSettings:Issuer"] = "TemplateProjectTestIssuer",
            ["JwtSettings:Audience"] = "TemplateProjectTestAudience",
            ["JwtSettings:AccessTokenExpirationMinutes"] = "30"
        };

        var differentConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(differentConfigDict!)
            .Build();

        var differentService = new JwtTokenService(differentConfig);

        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var tokenFromDifferentService = differentService.GenerateAccessToken(user);

        // Act - Validate with original service (different secret key)
        var result = _service.ValidateToken(tokenFromDifferentService);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.InvalidSignature");
    }

    #endregion

    #region GetExpirationSeconds Tests

    [Fact]
    public void GetExpirationSeconds_ShouldReturnCorrectValue()
    {
        // Act
        var expirationSeconds = _service.GetExpirationSeconds();

        // Assert
        expirationSeconds.Should().Be(30 * 60); // 30 minutes in seconds
    }

    #endregion
}
