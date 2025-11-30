using FluentAssertions;
using FluentValidation.TestHelper;
using TemplateProject.Application.Users.SocialAuth.GoogleLogin;
using TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;
using TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;

namespace TemplateProject.Application.UnitTests.Validators;

/// <summary>
/// Tests for social authentication validators.
/// </summary>
public class SocialAuthValidatorsTests
{
    #region GoogleLoginCommandValidator Tests

    public class GoogleLoginCommandValidatorTests
    {
        private readonly GoogleLoginCommandValidator _validator;

        public GoogleLoginCommandValidatorTests()
        {
            _validator = new GoogleLoginCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.google.idtoken",
                DeviceType = "Mobile",
                OperatingSystem = "Android",
                Browser = "Chrome",
                UserAgent = "Mozilla/5.0",
                IpAddress = "192.168.1.1"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithMinimalValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange - Only required fields
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.google.idtoken"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyGoogleIdToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = ""
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GoogleIdToken)
                .WithErrorMessage("Google ID token is required");
        }

        [Fact]
        public void Validate_WithTooLongGoogleIdToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = new string('a', 2049)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GoogleIdToken)
                .WithErrorMessage("Google ID token is too long");
        }

        [Fact]
        public void Validate_WithMaxLengthGoogleIdToken_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = new string('a', 2048)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.GoogleIdToken);
        }

        [Fact]
        public void Validate_WithTooLongDeviceType_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                DeviceType = new string('a', 51)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DeviceType)
                .WithErrorMessage("Device type cannot exceed 50 characters");
        }

        [Fact]
        public void Validate_WithTooLongOperatingSystem_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                OperatingSystem = new string('a', 101)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.OperatingSystem)
                .WithErrorMessage("Operating system cannot exceed 100 characters");
        }

        [Fact]
        public void Validate_WithTooLongBrowser_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                Browser = new string('a', 101)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Browser)
                .WithErrorMessage("Browser cannot exceed 100 characters");
        }

        [Fact]
        public void Validate_WithTooLongUserAgent_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                UserAgent = new string('a', 501)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserAgent)
                .WithErrorMessage("User agent cannot exceed 500 characters");
        }

        [Fact]
        public void Validate_WithTooLongIpAddress_ShouldHaveValidationError()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                IpAddress = new string('1', 46)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.IpAddress)
                .WithErrorMessage("IP address cannot exceed 45 characters");
        }

        [Theory]
        [InlineData("192.168.1.1")] // IPv4
        [InlineData("2001:0db8:85a3:0000:0000:8a2e:0370:7334")] // IPv6 (45 chars)
        public void Validate_WithValidIpAddresses_ShouldNotHaveValidationError(string ipAddress)
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                IpAddress = ipAddress
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.IpAddress);
        }

        [Fact]
        public void Validate_WithEmptyOptionalFields_ShouldNotValidateLength()
        {
            // Arrange
            var command = new GoogleLoginCommand
            {
                GoogleIdToken = "valid.token",
                DeviceType = "",
                OperatingSystem = "",
                Browser = "",
                UserAgent = "",
                IpAddress = ""
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert - Empty strings should not trigger length validation (only when not whitespace)
            result.ShouldNotHaveValidationErrorFor(x => x.DeviceType);
            result.ShouldNotHaveValidationErrorFor(x => x.OperatingSystem);
            result.ShouldNotHaveValidationErrorFor(x => x.Browser);
            result.ShouldNotHaveValidationErrorFor(x => x.UserAgent);
            result.ShouldNotHaveValidationErrorFor(x => x.IpAddress);
        }
    }

    #endregion

    #region LinkExternalProviderCommandValidator Tests

    public class LinkExternalProviderCommandValidatorTests
    {
        private readonly LinkExternalProviderCommandValidator _validator;

        public LinkExternalProviderCommandValidatorTests()
        {
            _validator = new LinkExternalProviderCommandValidator();
        }

        [Fact]
        public void Validate_WithValidGoogleCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                GoogleIdToken = "valid.google.idtoken"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.Empty,
                ProviderName = "google",
                GoogleIdToken = "valid.token"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required");
        }

        [Fact]
        public void Validate_WithEmptyProviderName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "",
                GoogleIdToken = "valid.token"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderName)
                .WithErrorMessage("Provider name is required");
        }

        [Fact]
        public void Validate_WithTooLongProviderName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = new string('a', 51),
                GoogleIdToken = "valid.token"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderName)
                .WithErrorMessage("Provider name cannot exceed 50 characters");
        }

        [Theory]
        [InlineData("facebook")]
        [InlineData("microsoft")]
        [InlineData("unsupported")]
        public void Validate_WithUnsupportedProviderName_ShouldHaveValidationError(string providerName)
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = providerName,
                GoogleIdToken = "valid.token"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderName)
                .WithErrorMessage("Invalid provider name. Supported providers: google");
        }

        [Theory]
        [InlineData("google")]
        [InlineData("Google")]
        [InlineData("GOOGLE")]
        public void Validate_WithValidProviderNameCaseInsensitive_ShouldNotHaveValidationError(string providerName)
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = providerName,
                GoogleIdToken = "valid.token"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ProviderName);
        }

        [Fact]
        public void Validate_WithGoogleProviderAndEmptyToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                GoogleIdToken = ""
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GoogleIdToken)
                .WithErrorMessage("Google ID token is required");
        }

        [Fact]
        public void Validate_WithGoogleProviderAndNullToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                GoogleIdToken = null
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GoogleIdToken)
                .WithErrorMessage("Google ID token is required");
        }

        [Fact]
        public void Validate_WithGoogleProviderAndTooLongToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                GoogleIdToken = new string('a', 2049)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.GoogleIdToken)
                .WithErrorMessage("Google ID token is too long");
        }

        [Fact]
        public void Validate_WithGoogleProviderAndMaxLengthToken_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new LinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                GoogleIdToken = new string('a', 2048)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.GoogleIdToken);
        }
    }

    #endregion

    #region UnlinkExternalProviderCommandValidator Tests

    public class UnlinkExternalProviderCommandValidatorTests
    {
        private readonly UnlinkExternalProviderCommandValidator _validator;

        public UnlinkExternalProviderCommandValidatorTests()
        {
            _validator = new UnlinkExternalProviderCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                ProviderId = "12345678901234567890"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.Empty,
                ProviderName = "google",
                ProviderId = "12345678901234567890"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required");
        }

        [Fact]
        public void Validate_WithEmptyProviderName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "",
                ProviderId = "12345678901234567890"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderName)
                .WithErrorMessage("Provider name is required");
        }

        [Fact]
        public void Validate_WithTooLongProviderName_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = new string('a', 51),
                ProviderId = "12345678901234567890"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderName)
                .WithErrorMessage("Provider name cannot exceed 50 characters");
        }

        [Fact]
        public void Validate_WithEmptyProviderId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                ProviderId = ""
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderId)
                .WithErrorMessage("Provider ID is required");
        }

        [Fact]
        public void Validate_WithNullProviderId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                ProviderId = null!
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderId)
                .WithErrorMessage("Provider ID is required");
        }

        [Fact]
        public void Validate_WithTooLongProviderId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                ProviderId = new string('1', 257)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ProviderId)
                .WithErrorMessage("Provider ID cannot exceed 256 characters");
        }

        [Fact]
        public void Validate_WithMaxLengthProviderId_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = "google",
                ProviderId = new string('1', 256)
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ProviderId);
        }

        [Theory]
        [InlineData("google")]
        [InlineData("facebook")]
        [InlineData("microsoft")]
        public void Validate_WithVariousProviderNames_ShouldNotHaveValidationError(string providerName)
        {
            // Arrange - No validation on supported providers for unlinking
            var command = new UnlinkExternalProviderCommand
            {
                UserId = Guid.NewGuid(),
                ProviderName = providerName,
                ProviderId = "12345678901234567890"
            };

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ProviderName);
        }
    }

    #endregion
}
