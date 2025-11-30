using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.Application.Users.Login;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Validators;

public class LoginUserValidatorTests
{
    private readonly Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>> _queryHandlerMock;
    private readonly LoginUserValidator _validator;

    public LoginUserValidatorTests()
    {
        _queryHandlerMock = new Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>>();
        _validator = new LoginUserValidator(_queryHandlerMock.Object);
    }

    #region Valid Command Tests

    [Fact]
    public async Task Validate_WithValidCommandAndConfirmedEmail_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = CreateValidCommand();
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_WithValidCommandAndUsername_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = CreateValidCommand() with { EmailOrUsername = "johndoe" };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion

    #region EmailOrUsername Validation Tests

    [Fact]
    public async Task Validate_WithEmptyEmailOrUsername_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { EmailOrUsername = "" };

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmailOrUsername)
            .WithErrorMessage("Email or username is required.");
    }

    [Fact]
    public async Task Validate_WithNullEmailOrUsername_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { EmailOrUsername = null! };

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmailOrUsername)
            .WithErrorMessage("Email or username is required.");
    }

    [Fact]
    public async Task Validate_WithNonExistingEmailOrUsername_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand();
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(false, false)));

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmailOrUsername)
            .WithErrorMessage("Invalid credentials.");
    }

    [Fact]
    public async Task Validate_WithExistingButUnconfirmedEmail_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand();
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmailOrUsername)
            .WithErrorMessage("Email is not confirmed or does not exist.");
    }

    [Fact]
    public async Task Validate_WithExistingAndConfirmedEmail_ShouldNotHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand();
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EmailOrUsername);
    }

    [Theory]
    [InlineData("user@example.com")] // Email format
    [InlineData("username123")] // Username format
    [InlineData("user_name")] // Username with underscore
    public async Task Validate_WithVariousValidFormats_ShouldCallQueryHandler(string emailOrUsername)
    {
        // Arrange
        var command = CreateValidCommand() with { EmailOrUsername = emailOrUsername };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        _queryHandlerMock.Verify(
            x => x.Handle(It.Is<ConfirmableUserQuery>(q => q.EmailOrUserName == emailOrUsername), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Password Validation Tests

    [Fact]
    public async Task Validate_WithEmptyPassword_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "" };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password is required.");
    }

    [Fact]
    public async Task Validate_WithNullPassword_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = null! };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password is required.");
    }

    [Fact]
    public async Task Validate_WithWhitespacePassword_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "   " };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password is required.");
    }

    [Fact]
    public async Task Validate_WithValidPassword_ShouldNotHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "AnyPasswordHere123!" };
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Password);
    }

    #endregion

    #region Integration Tests - Combined Scenarios

    [Fact]
    public async Task Validate_WithAllFieldsEmpty_ShouldHaveMultipleValidationErrors()
    {
        // Arrange
        var command = new LoginUserCommand("", "", null, null);

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task Validate_WithValidCredentialsButUserNotConfirmed_ShouldHaveValidationErrorOnEmailOrUsername()
    {
        // Arrange
        var command = CreateValidCommand();
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmailOrUsername)
            .WithErrorMessage("Email is not confirmed or does not exist.");
        result.ShouldNotHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public async Task Validate_WithValidCredentialsAndConfirmedUser_ShouldPassValidation()
    {
        // Arrange
        var command = CreateValidCommand();
        SetupQueryHandlerForExistingConfirmedUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    #endregion

    #region Context Data Tests

    [Fact]
    public async Task Validate_ShouldStoreConfirmableUserInContext()
    {
        // Arrange
        var command = CreateValidCommand();
        var expectedResponse = Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, true));
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.IsValid.Should().BeTrue();
        // Verify the query handler was called to populate context
        _queryHandlerMock.Verify(
            x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Helper Methods

    private static LoginUserCommand CreateValidCommand()
    {
        return new LoginUserCommand(
            EmailOrUsername: "john.doe@example.com",
            Password: "Password123!",
            TwoFactorCode: null,
            RecoveryCode: null
        );
    }

    private void SetupQueryHandlerForExistingConfirmedUser()
    {
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, true)));
    }

    #endregion
}
