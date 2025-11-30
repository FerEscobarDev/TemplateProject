using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.Domain.Users.Services;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity factory methods and creation logic.
/// </summary>
public class UserCreationTests
{
    private const string ValidFirstName = "John";
    private const string ValidLastName = "Doe";
    private const string ValidUserName = "johndoe";
    private const string ValidEmail = "john.doe@example.com";
    private const string ValidPasswordHash = "$2a$11$hashedpassword123456789012345678";

    [Fact]
    public void Create_WithValidData_ShouldReturnSuccessResult()
    {
        // Act
        var result = User.Create(
            ValidFirstName,
            ValidLastName,
            ValidUserName,
            ValidEmail,
            ValidPasswordHash);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithValidData_ShouldSetAllProperties()
    {
        // Act
        var result = User.Create(
            ValidFirstName,
            ValidLastName,
            ValidUserName,
            ValidEmail,
            ValidPasswordHash);

        // Assert
        var user = result.Value;
        user.Id.Should().NotBeEmpty();
        user.PersonName.FirstName.Should().Be(ValidFirstName);
        user.PersonName.LastName.Should().Be(ValidLastName);
        user.UserName.Value.Should().Be(ValidUserName);
        user.Email.Value.Should().Be(ValidEmail.ToLowerInvariant());
        user.PasswordHash.Should().Be(ValidPasswordHash);
        user.EmailConfirmed.Should().BeFalse();
        user.IsActive.Should().BeTrue();
        user.TwoFactorEnabled.Should().BeFalse();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Create_WithValidData_ShouldRaiseUserRegisteredDomainEvent()
    {
        // Act
        var result = User.Create(
            ValidFirstName,
            ValidLastName,
            ValidUserName,
            ValidEmail,
            ValidPasswordHash);

        // Assert
        var user = result.Value;
        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().HaveCount(1);

        var registeredEvent = domainEvents.First() as UserRegisteredDomainEvent;
        registeredEvent.Should().NotBeNull();
        registeredEvent!.UserId.Should().Be(user.Id);
        registeredEvent.Email.Should().Be(ValidEmail);
        registeredEvent.FirstName.Should().Be(ValidFirstName);
        registeredEvent.LastName.Should().Be(ValidLastName);
    }

    [Theory]
    [InlineData("", ValidLastName, ValidUserName, ValidEmail, ValidPasswordHash)]
    [InlineData(ValidFirstName, "", ValidUserName, ValidEmail, ValidPasswordHash)]
    public void Create_WithEmptyName_ShouldReturnFailure(
        string firstName,
        string lastName,
        string userName,
        string email,
        string passwordHash)
    {
        // Act
        var result = User.Create(firstName, lastName, userName, email, passwordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
    }

    [Theory]
    [InlineData("ab", ValidEmail)]
    [InlineData("this-is-a-very-long-username-that-exceeds-the-maximum-length", ValidEmail)]
    [InlineData("invalid user", ValidEmail)]
    [InlineData("invalid@user", ValidEmail)]
    public void Create_WithInvalidUserName_ShouldReturnFailure(
        string userName,
        string email)
    {
        // Act
        var result = User.Create(ValidFirstName, ValidLastName, userName, email, ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("user@.com")]
    public void Create_WithInvalidEmail_ShouldReturnFailure(string email)
    {
        // Act
        var result = User.Create(
            ValidFirstName,
            ValidLastName,
            ValidUserName,
            email,
            ValidPasswordHash);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
    }

    [Fact]
    public void Create_MultipleTimes_ShouldCreateDifferentUsers()
    {
        // Act
        var user1 = User.Create(ValidFirstName, ValidLastName, ValidUserName, ValidEmail, ValidPasswordHash).Value;
        var user2 = User.Create(ValidFirstName, ValidLastName, ValidUserName, ValidEmail, ValidPasswordHash).Value;

        // Assert
        user1.Id.Should().NotBe(user2.Id);
        user1.CreatedAt.Should().BeOnOrBefore(user2.CreatedAt);
    }

    [Fact]
    public void Create_ShouldInitializeEmptyCollections()
    {
        // Act
        var result = User.Create(
            ValidFirstName,
            ValidLastName,
            ValidUserName,
            ValidEmail,
            ValidPasswordHash);

        // Assert
        var user = result.Value;
        user.RefreshTokens.Should().BeEmpty();
        user.UserRoles.Should().BeEmpty();
        user.UserPermissions.Should().BeEmpty();
        user.ExternalIdentities.Should().BeEmpty();
    }
}
