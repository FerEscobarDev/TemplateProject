using FluentAssertions;
using FluentValidation.TestHelper;
using TemplateProject.Application.Users.Sessions.Commands;

namespace TemplateProject.Application.UnitTests.Validators;

/// <summary>
/// Tests for session management validators.
/// </summary>
public class SessionManagementValidatorsTests
{
    #region RevokeSessionCommandValidator Tests

    public class RevokeSessionCommandValidatorTests
    {
        private readonly RevokeSessionCommandValidator _validator;

        public RevokeSessionCommandValidatorTests()
        {
            _validator = new RevokeSessionCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommandWithoutReason_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithValidCommandWithReason_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: "User requested session revocation"
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.Empty,
                SessionId: Guid.NewGuid(),
                Reason: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required.");
        }

        [Fact]
        public void Validate_WithEmptySessionId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.Empty,
                Reason: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.SessionId)
                .WithErrorMessage("Session ID is required.");
        }

        [Fact]
        public void Validate_WithTooLongReason_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: new string('a', 501)
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Reason)
                .WithErrorMessage("Reason cannot exceed 500 characters.");
        }

        [Fact]
        public void Validate_WithMaximumLengthReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: new string('a', 500)
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithEmptyReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: ""
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithWhitespaceReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: "   "
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Theory]
        [InlineData("Short reason")]
        [InlineData("This is a longer reason explaining why the session needs to be revoked")]
        public void Validate_WithVariousValidReasons_ShouldNotHaveValidationError(string reason)
        {
            // Arrange
            var command = new RevokeSessionCommand(
                UserId: Guid.NewGuid(),
                SessionId: Guid.NewGuid(),
                Reason: reason
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }
    }

    #endregion

    #region RevokeAllSessionsCommandValidator Tests

    public class RevokeAllSessionsCommandValidatorTests
    {
        private readonly RevokeAllSessionsCommandValidator _validator;

        public RevokeAllSessionsCommandValidatorTests()
        {
            _validator = new RevokeAllSessionsCommandValidator();
        }

        [Fact]
        public void Validate_WithValidCommandWithoutExceptSession_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: null,
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithValidCommandWithExceptSession_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: "Security measure",
                ExceptSessionId: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_WithEmptyUserId_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.Empty,
                Reason: null,
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.UserId)
                .WithErrorMessage("User ID is required.");
        }

        [Fact]
        public void Validate_WithTooLongReason_ShouldHaveValidationError()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: new string('a', 501),
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Reason)
                .WithErrorMessage("Reason cannot exceed 500 characters.");
        }

        [Fact]
        public void Validate_WithMaximumLengthReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: new string('a', 500),
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithEmptyReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: "",
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithWhitespaceReason_ShouldNotHaveValidationError()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: "   ",
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithEmptyExceptSessionId_ShouldNotHaveValidationError()
        {
            // Arrange - ExceptSessionId is optional, even Guid.Empty is valid
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: null,
                ExceptSessionId: Guid.Empty
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.ExceptSessionId);
        }

        [Theory]
        [InlineData("User requested logout from all devices")]
        [InlineData("Security breach detected, revoking all sessions")]
        [InlineData("Password changed, all sessions must be revoked")]
        public void Validate_WithVariousValidReasons_ShouldNotHaveValidationError(string reason)
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: reason,
                ExceptSessionId: null
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.ShouldNotHaveValidationErrorFor(x => x.Reason);
        }

        [Fact]
        public void Validate_WithAllFieldsPopulated_ShouldNotHaveValidationErrors()
        {
            // Arrange
            var command = new RevokeAllSessionsCommand(
                UserId: Guid.NewGuid(),
                Reason: "Complete validation test",
                ExceptSessionId: Guid.NewGuid()
            );

            // Act
            var result = _validator.TestValidate(command);

            // Assert
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
        }
    }

    #endregion
}
