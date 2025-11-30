using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetConfirmableUser;
using TemplateProject.Application.Users.Register;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.UnitTests.Validators;

public class RegisterUserCommandValidatorTests
{
    private readonly Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>> _queryHandlerMock;
    private readonly RegisterUserValidator _validator;

    public RegisterUserCommandValidatorTests()
    {
        _queryHandlerMock = new Mock<IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>>();
        _validator = new RegisterUserValidator(_queryHandlerMock.Object);
    }

    #region Valid Command Tests

    [Fact]
    public async Task Validate_WithValidCommand_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = CreateValidCommand();
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion

    #region FirstName Validation Tests

    [Fact]
    public async Task Validate_WithEmptyFirstName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { FirstName = "" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FirstName)
            .WithErrorMessage("First name is required.");
    }

    [Theory]
    [InlineData("ab")] // Too short (2 characters)
    [InlineData("a")] // Too short (1 character)
    public async Task Validate_WithTooShortFirstName_ShouldHaveValidationError(string firstName)
    {
        // Arrange
        var command = CreateValidCommand() with { FirstName = firstName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FirstName)
            .WithErrorMessage("First must be between 3 and 250 characters.");
    }

    [Fact]
    public async Task Validate_WithTooLongFirstName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { FirstName = new string('a', 251) };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FirstName)
            .WithErrorMessage("First must be between 3 and 250 characters.");
    }

    [Theory]
    [InlineData("John123")] // Contains numbers
    [InlineData("John@Doe")] // Contains special characters
    [InlineData("John_Doe")] // Contains underscore
    public async Task Validate_WithInvalidCharactersInFirstName_ShouldHaveValidationError(string firstName)
    {
        // Arrange
        var command = CreateValidCommand() with { FirstName = firstName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FirstName)
            .WithErrorMessage("First name can only contain letters.");
    }

    [Theory]
    [InlineData("José")] // Spanish accents
    [InlineData("María")] // Spanish accents
    [InlineData("John Doe")] // Space is allowed
    public async Task Validate_WithValidFirstNameWithAccents_ShouldNotHaveValidationError(string firstName)
    {
        // Arrange
        var command = CreateValidCommand() with { FirstName = firstName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.FirstName);
    }

    #endregion

    #region LastName Validation Tests

    [Fact]
    public async Task Validate_WithEmptyLastName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { LastName = "" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.LastName)
            .WithErrorMessage("LastName name is required.");
    }

    [Theory]
    [InlineData("ab")] // Too short
    [InlineData("a")] // Too short
    public async Task Validate_WithTooShortLastName_ShouldHaveValidationError(string lastName)
    {
        // Arrange
        var command = CreateValidCommand() with { LastName = lastName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.LastName)
            .WithErrorMessage("LastName must be between 3 and 250 characters.");
    }

    [Fact]
    public async Task Validate_WithTooLongLastName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { LastName = new string('a', 251) };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.LastName)
            .WithErrorMessage("LastName must be between 3 and 250 characters.");
    }

    [Theory]
    [InlineData("Doe123")] // Contains numbers
    [InlineData("Doe@Test")] // Contains special characters
    public async Task Validate_WithInvalidCharactersInLastName_ShouldHaveValidationError(string lastName)
    {
        // Arrange
        var command = CreateValidCommand() with { LastName = lastName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.LastName)
            .WithErrorMessage("LastName name can only contain letters.");
    }

    #endregion

    #region Email Validation Tests

    [Fact]
    public async Task Validate_WithEmptyEmail_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Email = "" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("Email is required.");
    }

    [Theory]
    [InlineData("invalid-email")] // Missing @
    [InlineData("@example.com")] // Missing local part
    [InlineData("test@")] // Missing domain
    [InlineData("test..test@example.com")] // Double dots
    public async Task Validate_WithInvalidEmailFormat_ShouldHaveValidationError(string email)
    {
        // Arrange
        var command = CreateValidCommand() with { Email = email };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("Invalid email format.");
    }

    [Fact]
    public async Task Validate_WithExistingEmail_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand();
        _queryHandlerMock
            .Setup(x => x.Handle(It.Is<ConfirmableUserQuery>(q => q.EmailOrUserName == command.Email), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Email)
            .WithErrorMessage("Invalid email address.");
    }

    #endregion

    #region UserName Validation Tests

    [Fact]
    public async Task Validate_WithEmptyUserName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = "" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username is required.");
    }

    [Theory]
    [InlineData("ab")] // Too short
    [InlineData("a")] // Too short
    public async Task Validate_WithTooShortUserName_ShouldHaveValidationError(string userName)
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = userName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username must be between 3 and 20 characters.");
    }

    [Fact]
    public async Task Validate_WithTooLongUserName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = new string('a', 21) };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username must be between 3 and 20 characters.");
    }

    [Theory]
    [InlineData("user@name")] // Contains @
    [InlineData("user name")] // Contains space
    [InlineData("user!name")] // Contains special char
    public async Task Validate_WithInvalidCharactersInUserName_ShouldHaveValidationError(string userName)
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = userName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username can only contain letters, numbers, underscores, and hyphens.");
    }

    [Theory]
    [InlineData("1username")] // Starts with number
    [InlineData("2test")] // Starts with number
    public async Task Validate_WithUserNameStartingWithNumber_ShouldHaveValidationError(string userName)
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = userName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username cannot start with a number.");
    }

    [Theory]
    [InlineData("-username")] // Starts with hyphen
    [InlineData("_username")] // Starts with underscore
    public async Task Validate_WithUserNameStartingWithSymbol_ShouldHaveValidationError(string userName)
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = userName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username cannot start with a symbol.");
    }

    [Fact]
    public async Task Validate_WithExistingUserName_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand();
        _queryHandlerMock
            .Setup(x => x.Handle(It.Is<ConfirmableUserQuery>(q => q.EmailOrUserName == command.UserName), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(true, false)));

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserName)
            .WithErrorMessage("Username is not available.");
    }

    [Theory]
    [InlineData("user_name")] // Valid with underscore
    [InlineData("user-name")] // Valid with hyphen
    [InlineData("user123")] // Valid with numbers (not starting)
    [InlineData("UserName")] // Valid with mixed case
    public async Task Validate_WithValidUserName_ShouldNotHaveValidationError(string userName)
    {
        // Arrange
        var command = CreateValidCommand() with { UserName = userName };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.UserName);
    }

    #endregion

    #region Password Validation Tests

    [Fact]
    public async Task Validate_WithEmptyPassword_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password is required.");
    }

    [Theory]
    [InlineData("Short1!")] // Too short (7 characters)
    [InlineData("Test1!")] // Too short (6 characters)
    public async Task Validate_WithTooShortPassword_ShouldHaveValidationError(string password)
    {
        // Arrange
        var command = CreateValidCommand() with { Password = password, ConfirmPassword = password };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password must be at least 8 characters long.");
    }

    [Theory]
    [InlineData("password123!")] // No uppercase
    [InlineData("alllowercase1!")] // No uppercase
    public async Task Validate_WithPasswordMissingUppercase_ShouldHaveValidationError(string password)
    {
        // Arrange
        var command = CreateValidCommand() with { Password = password, ConfirmPassword = password };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password must contain at least one uppercase letter.");
    }

    [Theory]
    [InlineData("PASSWORD123!")] // No lowercase
    [InlineData("ALLUPPERCASE1!")] // No lowercase
    public async Task Validate_WithPasswordMissingLowercase_ShouldHaveValidationError(string password)
    {
        // Arrange
        var command = CreateValidCommand() with { Password = password, ConfirmPassword = password };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password must contain at least one lowercase letter.");
    }

    [Theory]
    [InlineData("Password!")] // No number
    [InlineData("NoNumbers!@#")] // No number
    public async Task Validate_WithPasswordMissingNumber_ShouldHaveValidationError(string password)
    {
        // Arrange
        var command = CreateValidCommand() with { Password = password, ConfirmPassword = password };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password must contain at least one number.");
    }

    [Theory]
    [InlineData("Password123")] // No special character
    [InlineData("NoSpecialChar1")] // No special character
    public async Task Validate_WithPasswordMissingSpecialCharacter_ShouldHaveValidationError(string password)
    {
        // Arrange
        var command = CreateValidCommand() with { Password = password, ConfirmPassword = password };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password)
            .WithErrorMessage("Password must contain at least one special character.");
    }

    #endregion

    #region ConfirmPassword Validation Tests

    [Fact]
    public async Task Validate_WithMismatchedPasswords_ShouldHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "Password123!", ConfirmPassword = "DifferentPass123!" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ConfirmPassword)
            .WithErrorMessage("Passwords do not match.");
    }

    [Fact]
    public async Task Validate_WithMatchingPasswords_ShouldNotHaveValidationError()
    {
        // Arrange
        var command = CreateValidCommand() with { Password = "Password123!", ConfirmPassword = "Password123!" };
        SetupQueryHandlerForNonExistingUser();

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.ConfirmPassword);
    }

    #endregion

    #region Helper Methods

    private static RegisterUserCommand CreateValidCommand()
    {
        return new RegisterUserCommand
        {
            Email = "john.doe@example.com",
            UserName = "johndoe",
            FirstName = "John",
            LastName = "Doe",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };
    }

    private void SetupQueryHandlerForNonExistingUser()
    {
        _queryHandlerMock
            .Setup(x => x.Handle(It.IsAny<ConfirmableUserQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<ConfirmableUserResponse>.Success(new ConfirmableUserResponse(false, false)));
    }

    #endregion
}
