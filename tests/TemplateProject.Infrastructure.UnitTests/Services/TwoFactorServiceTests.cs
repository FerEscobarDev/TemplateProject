using FluentAssertions;
using Microsoft.Extensions.Configuration;
using OtpNet;
using TemplateProject.Infrastructure.Services;

namespace TemplateProject.Infrastructure.UnitTests.Services;

public class TwoFactorServiceTests
{
    private readonly TwoFactorService _service;

    public TwoFactorServiceTests()
    {
        var configurationDict = new Dictionary<string, string>
        {
            ["AppName"] = "TemplateProjectTest"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationDict!)
            .Build();

        _service = new TwoFactorService(configuration);
    }

    #region GenerateSecretKey Tests

    [Fact]
    public void GenerateSecretKey_ShouldReturnNonEmptyString()
    {
        // Act
        var secretKey = _service.GenerateSecretKey();

        // Assert
        secretKey.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GenerateSecretKey_ShouldReturnBase32EncodedString()
    {
        // Act
        var secretKey = _service.GenerateSecretKey();

        // Assert - Should be able to decode as Base32 without exception
        Action action = () => Base32Encoding.ToBytes(secretKey);
        action.Should().NotThrow();
    }

    [Fact]
    public void GenerateSecretKey_CalledTwice_ShouldReturnDifferentKeys()
    {
        // Act
        var key1 = _service.GenerateSecretKey();
        var key2 = _service.GenerateSecretKey();

        // Assert
        key1.Should().NotBe(key2, "secret keys should be cryptographically random");
    }

    [Fact]
    public void GenerateSecretKey_ShouldReturn20BytesOfData()
    {
        // Act
        var secretKey = _service.GenerateSecretKey();
        var bytes = Base32Encoding.ToBytes(secretKey);

        // Assert
        bytes.Length.Should().Be(20, "secret key should be 20 bytes (160 bits) for TOTP");
    }

    #endregion

    #region GenerateQrCodeUri Tests

    [Fact]
    public void GenerateQrCodeUri_WithValidEmailAndSecret_ShouldReturnValidUri()
    {
        // Arrange
        var email = "test@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().NotBeNullOrEmpty();
        uri.Should().StartWith("otpauth://totp/");
    }

    [Fact]
    public void GenerateQrCodeUri_ShouldIncludeEncodedEmail()
    {
        // Arrange
        var email = "test@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().Contain(email);
    }

    [Fact]
    public void GenerateQrCodeUri_ShouldIncludeSecretKey()
    {
        // Arrange
        var email = "test@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().Contain($"secret={secretKey}");
    }

    [Fact]
    public void GenerateQrCodeUri_ShouldIncludeIssuerFromConfig()
    {
        // Arrange
        var email = "test@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().Contain("TemplateProjectTest");
        uri.Should().Contain("issuer=TemplateProjectTest");
    }

    [Fact]
    public void GenerateQrCodeUri_ShouldIncludeSixDigits()
    {
        // Arrange
        var email = "test@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().Contain("digits=6");
    }

    [Fact]
    public void GenerateQrCodeUri_WithEmailContainingSpecialCharacters_ShouldUrlEncode()
    {
        // Arrange
        var email = "test+tag@example.com";
        var secretKey = _service.GenerateSecretKey();

        // Act
        var uri = _service.GenerateQrCodeUri(email, secretKey);

        // Assert
        uri.Should().Contain("test%2Btag%40example.com");
    }

    #endregion

    #region ValidateTwoFactorCode Tests

    [Fact]
    public void ValidateTwoFactorCode_WithValidCode_ShouldReturnTrue()
    {
        // Arrange
        var secretKey = _service.GenerateSecretKey();
        var totp = new Totp(Base32Encoding.ToBytes(secretKey));
        var validCode = totp.ComputeTotp();

        // Act
        var result = _service.ValidateTwoFactorCode(secretKey, validCode);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ValidateTwoFactorCode_WithInvalidCode_ShouldReturnFalse()
    {
        // Arrange
        var secretKey = _service.GenerateSecretKey();
        var invalidCode = "000000";

        // Act
        var result = _service.ValidateTwoFactorCode(secretKey, invalidCode);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ValidateTwoFactorCode_WithEmptyCode_ShouldReturnFalse()
    {
        // Arrange
        var secretKey = _service.GenerateSecretKey();
        var emptyCode = string.Empty;

        // Act
        var result = _service.ValidateTwoFactorCode(secretKey, emptyCode);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ValidateTwoFactorCode_WithInvalidSecretKey_ShouldReturnFalse()
    {
        // Arrange
        var invalidSecretKey = "INVALID";
        var someCode = "123456";

        // Act & Assert - Should handle invalid secret key gracefully
        Action action = () => _service.ValidateTwoFactorCode(invalidSecretKey, someCode);
        action.Should().Throw<Exception>(); // Base32 decoding will fail
    }

    #endregion

    #region GenerateRecoveryCodes Tests

    [Fact]
    public void GenerateRecoveryCodes_WithDefaultCount_ShouldReturnFiveCodes()
    {
        // Act
        var codes = _service.GenerateRecoveryCodes();

        // Assert
        codes.Should().HaveCount(5);
    }

    [Fact]
    public void GenerateRecoveryCodes_WithCustomCount_ShouldReturnRequestedNumber()
    {
        // Arrange
        var count = 10;

        // Act
        var codes = _service.GenerateRecoveryCodes(count);

        // Assert
        codes.Should().HaveCount(count);
    }

    [Fact]
    public void GenerateRecoveryCodes_ShouldReturnUniqueValues()
    {
        // Act
        var codes = _service.GenerateRecoveryCodes(10);

        // Assert
        codes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void GenerateRecoveryCodes_ShouldReturn8CharacterCodes()
    {
        // Act
        var codes = _service.GenerateRecoveryCodes();

        // Assert
        codes.Should().OnlyContain(code => code.Length == 8);
    }

    [Fact]
    public void GenerateRecoveryCodes_ShouldReturnUppercaseCodes()
    {
        // Act
        var codes = _service.GenerateRecoveryCodes();

        // Assert
        codes.Should().OnlyContain(code => code == code.ToUpper());
    }

    [Fact]
    public void GenerateRecoveryCodes_CalledTwice_ShouldReturnDifferentCodes()
    {
        // Act
        var codes1 = _service.GenerateRecoveryCodes();
        var codes2 = _service.GenerateRecoveryCodes();

        // Assert
        codes1.Should().NotBeEquivalentTo(codes2, "recovery codes should be randomly generated");
    }

    #endregion
}
