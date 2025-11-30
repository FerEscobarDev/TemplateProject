using FluentAssertions;
using FluentValidation.TestHelper;
using TemplateProject.Application.Users.RefreshToken;

namespace TemplateProject.Application.UnitTests.Validators;

public class RefreshTokenValidatorTests
{
    private readonly RefreshTokenValidator _validator;

    public RefreshTokenValidatorTests()
    {
        _validator = new RefreshTokenValidator();
    }

    #region Valid Command Tests

    [Fact]
    public void Validate_WithValidRefreshToken_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = new RefreshTokenCommand("valid-refresh-token-here");

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithLongRefreshToken_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var longToken = new string('a', 500);
        var command = new RefreshTokenCommand(longToken);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion

    #region RefreshToken Validation Tests

    [Fact]
    public void Validate_WithEmptyRefreshToken_ShouldHaveValidationError()
    {
        // Arrange
        var command = new RefreshTokenCommand("");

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
        var command = new RefreshTokenCommand(null!);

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
        var command = new RefreshTokenCommand("   ");

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RefreshToken)
            .WithErrorMessage("Refresh token is required.");
    }

    [Theory]
    [InlineData("token123")]
    [InlineData("abcdef-12345-67890")]
    [InlineData("REFRESH_TOKEN_HERE")]
    public void Validate_WithVariousValidTokenFormats_ShouldNotHaveValidationErrors(string token)
    {
        // Arrange
        var command = new RefreshTokenCommand(token);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion
}
