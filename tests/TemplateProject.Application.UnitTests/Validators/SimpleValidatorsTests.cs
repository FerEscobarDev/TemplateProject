using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.ConfirmEmail;
using TemplateProject.Application.Users.ForgotPassword;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.Application.Users.Logout;
using TemplateProject.Application.Users.ResendConfirmEmail;
using TemplateProject.Application.Users.ResetPassword;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Validators;

/// <summary>
/// Tests for simple validators that validate single or few properties.
/// Grouped together to reduce code duplication and test file count.
/// </summary>
public class SimpleValidatorsTests
{
    #region ConfirmEmailCommandValidator Tests

    public class ConfirmEmailCommandValidatorTests
    {
        private readonly ConfirmEmailCommandValidator _validator;

        public ConfirmEmailCommandValidatorTests()
        {
            _validator = new ConfirmEmailCommandValidator();
        }

        [Fact]
        public void Validate_WithValidToken_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new ConfirmEmailCommand("valid-token-here");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ConfirmEmailCommand("");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Token)
                .WithErrorMessage("Token is required.");
        }

        [Fact]
        public void Validate_WithNullToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ConfirmEmailCommand(null!);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Token)
                .WithErrorMessage("Token is required.");
        }

        [Fact]
        public void Validate_WithWhitespaceToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ConfirmEmailCommand("   ");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Token)
                .WithErrorMessage("Token is required.");
        }

        [Theory]
        [InlineData("short")]
        [InlineData("very-long-token-string-with-multiple-characters-12345")]
        [InlineData("token_with_underscore")]
        public void Validate_WithVariousValidTokens_ShouldNotHaveValidationErrors(string token)
        {
            // Arrange
            var command = new ConfirmEmailCommand(token);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }
    }

    #endregion

    #region ForgotPasswordValidator Tests

    public class ForgotPasswordValidatorTests
    {
        private readonly ForgotPasswordValidator _validator;

        public ForgotPasswordValidatorTests()
        {
            _validator = new ForgotPasswordValidator();
        }

        [Fact]
        public void Validate_WithValidEmail_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new ForgotPasswordCommand("user@example.com");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ForgotPasswordCommand("");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Email is required.");
        }

        [Fact]
        public void Validate_WithNullEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ForgotPasswordCommand(null!);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Email is required.");
        }

        [Fact]
        public void Validate_WithWhitespaceEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ForgotPasswordCommand("   ");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Email is required.");
        }

        [Theory]
        [InlineData("invalid-email")]
        [InlineData("@example.com")]
        [InlineData("test@")]
        [InlineData("user@example.com")]
        [InlineData("valid.email@subdomain.example.com")]
        public void Validate_WithAnyNonEmptyEmail_ShouldNotHaveValidationErrors(string email)
        {
            // NOTE: For security reasons (OWASP), the validator does NOT check email format
            // or user existence to prevent information disclosure attacks.
            // The handler itself always returns success regardless of email validity.

            // Arrange
            var command = new ForgotPasswordCommand(email);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }
    }

    #endregion

    #region ResetPasswordValidator Tests

    public class ResetPasswordValidatorTests
    {
        private readonly ResetPasswordValidator _validator;

        public ResetPasswordValidatorTests()
        {
            _validator = new ResetPasswordValidator();
        }

        [Fact]
        public void Validate_WithValidCommand_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new ResetPasswordCommand("valid-token", "NewPassword123!", "NewPassword123!");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResetPasswordCommand("", "NewPassword123!", "NewPassword123!");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Token)
                .WithErrorMessage("Reset token is required.");
        }

        [Fact]
        public void Validate_WithEmptyNewPassword_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResetPasswordCommand("token", "", "");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("New password is required.");
        }

        [Theory]
        [InlineData("Short1!")] // Too short (7 characters)
        [InlineData("Pass1!")] // Too short (6 characters)
        public void Validate_WithTooShortPassword_ShouldHaveValidationError(string password)
        {
            // Arrange
            var command = new ResetPasswordCommand("token", password, password);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("Password must be at least 8 characters long.");
        }

        [Theory]
        [InlineData("password123!")] // No uppercase
        public void Validate_WithPasswordMissingUppercase_ShouldHaveValidationError(string password)
        {
            // Arrange
            var command = new ResetPasswordCommand("token", password, password);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("Must contain at least one uppercase letter.");
        }

        [Theory]
        [InlineData("PASSWORD123!")] // No lowercase
        public void Validate_WithPasswordMissingLowercase_ShouldHaveValidationError(string password)
        {
            // Arrange
            var command = new ResetPasswordCommand("token", password, password);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("Must contain at least one lowercase letter.");
        }

        [Theory]
        [InlineData("Password!")] // No number
        public void Validate_WithPasswordMissingNumber_ShouldHaveValidationError(string password)
        {
            // Arrange
            var command = new ResetPasswordCommand("token", password, password);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("Must contain at least one number.");
        }

        [Theory]
        [InlineData("Password123")] // No special character
        public void Validate_WithPasswordMissingSpecialCharacter_ShouldHaveValidationError(string password)
        {
            // Arrange
            var command = new ResetPasswordCommand("token", password, password);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.NewPassword)
                .WithErrorMessage("Must contain at least one special character.");
        }

        [Fact]
        public void Validate_WithMismatchedPasswords_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResetPasswordCommand("token", "Password123!", "DifferentPassword123!");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
                .WithErrorMessage("Passwords do not match.");
        }

        [Fact]
        public void Validate_WithMatchingPasswords_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new ResetPasswordCommand("token", "Password123!", "Password123!");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ConfirmPassword);
        }
    }

    #endregion

    #region LogoutCommandValidator Tests

    public class LogoutCommandValidatorTests
    {
        private readonly LogoutCommandValidator _validator;

        public LogoutCommandValidatorTests()
        {
            _validator = new LogoutCommandValidator();
        }

        [Fact]
        public void Validate_WithValidRefreshToken_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new LogoutCommand("valid-refresh-token");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyRefreshToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LogoutCommand("");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RefreshToken)
                .WithErrorMessage("Refresh token is required.");
        }

        [Fact]
        public void Validate_WithNullRefreshToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LogoutCommand(null!);

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RefreshToken)
                .WithErrorMessage("Refresh token is required.");
        }

        [Fact]
        public void Validate_WithWhitespaceRefreshToken_ShouldHaveValidationError()
        {
            // Arrange
            var command = new LogoutCommand("   ");

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RefreshToken)
                .WithErrorMessage("Refresh token is required.");
        }
    }

    #endregion

    #region ResendConfirmationEmailValidator Tests

    public class ResendConfirmationEmailValidatorTests
    {
        private readonly Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>> _queryHandlerMock;
        private readonly ResendConfirmationEmailValidator _validator;

        public ResendConfirmationEmailValidatorTests()
        {
            _queryHandlerMock = new Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>>();
            _validator = new ResendConfirmationEmailValidator(_queryHandlerMock.Object);
        }

        [Fact]
        public async Task Validate_WithValidUnconfirmedEmail_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new ResendConfirmationEmailCommand("user@example.com");
            _queryHandlerMock
                .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public async Task Validate_WithEmptyEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResendConfirmationEmailCommand("");

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Email is required.");
        }

        [Theory]
        [InlineData("invalid-email")]
        [InlineData("@example.com")]
        [InlineData("test@")]
        public async Task Validate_WithInvalidEmailFormat_ShouldHaveValidationError(string email)
        {
            // Arrange
            var command = new ResendConfirmationEmailCommand(email);

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Invalid email format.");
        }

        [Fact]
        public async Task Validate_WithNonExistingEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResendConfirmationEmailCommand("nonexisting@example.com");
            _queryHandlerMock
                .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(false, false)));

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Invalid email.");
        }

        [Fact]
        public async Task Validate_WithAlreadyConfirmedEmail_ShouldHaveValidationError()
        {
            // Arrange
            var command = new ResendConfirmationEmailCommand("confirmed@example.com");
            _queryHandlerMock
                .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, true)));

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email)
                .WithErrorMessage("Email is already confirmed.");
        }

        [Fact]
        public async Task Validate_WithValidEmail_ShouldCallQueryHandler()
        {
            // Arrange
            var email = "user@example.com";
            var command = new ResendConfirmationEmailCommand(email);
            _queryHandlerMock
                .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

            // Act
            var result = await _validator.TestValidateAsync(command);

            // Assert
            _queryHandlerMock.Verify(
                x => x.Handle(It.Is<ConfirmableUserQuery>(q => q.EmailOrUserName == email), It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }

    #endregion
}
