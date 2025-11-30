using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Moq;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.Infrastructure.Services;

namespace TemplateProject.Infrastructure.UnitTests.Services;

public class CryptographyServiceTests
{
    private readonly Mock<IPasswordHasher<User>> _passwordHasherMock;
    private readonly CryptographyService _service;

    public CryptographyServiceTests()
    {
        _passwordHasherMock = new Mock<IPasswordHasher<User>>();
        _service = new CryptographyService(_passwordHasherMock.Object);
    }

    #region HashPassword Tests

    [Fact]
    public void HashPassword_WithValidUserAndPassword_ShouldReturnHashedPassword()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var password = "SecurePassword123!";
        var expectedHash = "HashedPasswordResult";

        _passwordHasherMock
            .Setup(x => x.HashPassword(user, password))
            .Returns(expectedHash);

        // Act
        var result = _service.HashPassword(user, password);

        // Assert
        result.Should().Be(expectedHash);
        _passwordHasherMock.Verify(x => x.HashPassword(user, password), Times.Once);
    }

    [Fact]
    public void HashPassword_WithSamePasswordTwice_ShouldReturnDifferentHashes()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var password = "SecurePassword123!";

        _passwordHasherMock
            .SetupSequence(x => x.HashPassword(user, password))
            .Returns("Hash1")
            .Returns("Hash2");

        // Act
        var hash1 = _service.HashPassword(user, password);
        var hash2 = _service.HashPassword(user, password);

        // Assert
        hash1.Should().NotBe(hash2, "password hashes should include random salts");
    }

    #endregion

    #region VerifyPassword Tests

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var hashedPassword = "HashedPasswordResult";
        var providedPassword = "CorrectPassword123!";

        _passwordHasherMock
            .Setup(x => x.VerifyHashedPassword(user, hashedPassword, providedPassword))
            .Returns(PasswordVerificationResult.Success);

        // Act
        var result = _service.VerifyPassword(user, hashedPassword, providedPassword);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WithSuccessRehashNeeded_ShouldReturnTrue()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var hashedPassword = "OldHashedPasswordResult";
        var providedPassword = "CorrectPassword123!";

        _passwordHasherMock
            .Setup(x => x.VerifyHashedPassword(user, hashedPassword, providedPassword))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);

        // Act
        var result = _service.VerifyPassword(user, hashedPassword, providedPassword);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var hashedPassword = "HashedPasswordResult";
        var providedPassword = "WrongPassword123!";

        _passwordHasherMock
            .Setup(x => x.VerifyHashedPassword(user, hashedPassword, providedPassword))
            .Returns(PasswordVerificationResult.Failed);

        // Act
        var result = _service.VerifyPassword(user, hashedPassword, providedPassword);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithEmptyProvidedPassword_ShouldReturnFalse()
    {
        // Arrange
        var user = User.Create(
            "Test",
            "User",
            "testuser",
            "test@example.com",
            "HashedPassword123"
        ).Value;

        var hashedPassword = "HashedPasswordResult";
        var providedPassword = string.Empty;

        _passwordHasherMock
            .Setup(x => x.VerifyHashedPassword(user, hashedPassword, providedPassword))
            .Returns(PasswordVerificationResult.Failed);

        // Act
        var result = _service.VerifyPassword(user, hashedPassword, providedPassword);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region GenerateSecureToken Tests

    [Fact]
    public void GenerateSecureToken_ShouldReturnNonEmptyString()
    {
        // Act
        var token = _service.GenerateSecureToken();

        // Assert
        token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GenerateSecureToken_ShouldReturnBase64String()
    {
        // Act
        var token = _service.GenerateSecureToken();

        // Assert
        // Base64 strings should be valid when converted
        Action action = () => Convert.FromBase64String(token);
        action.Should().NotThrow<FormatException>();
    }

    [Fact]
    public void GenerateSecureToken_CalledTwice_ShouldReturnDifferentTokens()
    {
        // Act
        var token1 = _service.GenerateSecureToken();
        var token2 = _service.GenerateSecureToken();

        // Assert
        token1.Should().NotBe(token2, "secure tokens should be cryptographically random");
    }

    [Fact]
    public void GenerateSecureToken_ShouldReturn64BytesWorthOfData()
    {
        // Act
        var token = _service.GenerateSecureToken();
        var bytes = Convert.FromBase64String(token);

        // Assert
        bytes.Length.Should().Be(64, "token should be generated from 64 random bytes");
    }

    #endregion

    #region Hash Tests

    [Fact]
    public void Hash_WithValidInput_ShouldReturnHashedString()
    {
        // Arrange
        var input = "test-input-string";

        // Act
        var hash = _service.Hash(input);

        // Assert
        hash.Should().NotBeNullOrEmpty();
        hash.Should().NotBe(input);
    }

    [Fact]
    public void Hash_WithSameInput_ShouldReturnSameHash()
    {
        // Arrange
        var input = "consistent-input";

        // Act
        var hash1 = _service.Hash(input);
        var hash2 = _service.Hash(input);

        // Assert
        hash1.Should().Be(hash2, "SHA256 hash should be deterministic");
    }

    [Fact]
    public void Hash_WithDifferentInputs_ShouldReturnDifferentHashes()
    {
        // Arrange
        var input1 = "first-input";
        var input2 = "second-input";

        // Act
        var hash1 = _service.Hash(input1);
        var hash2 = _service.Hash(input2);

        // Assert
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void Hash_WithEmptyString_ShouldReturnValidHash()
    {
        // Arrange
        var input = string.Empty;

        // Act
        var hash = _service.Hash(input);

        // Assert
        hash.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Hash_ShouldReturnBase64EncodedSHA256()
    {
        // Arrange
        var input = "test-input";

        // Act
        var hash = _service.Hash(input);

        // Assert
        // SHA256 produces 32 bytes, which in Base64 is 44 characters (with padding)
        hash.Length.Should().Be(44);
        Action action = () => Convert.FromBase64String(hash);
        action.Should().NotThrow<FormatException>();
    }

    #endregion
}
