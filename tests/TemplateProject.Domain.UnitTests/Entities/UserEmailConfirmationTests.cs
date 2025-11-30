using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Domain.UnitTests.Entities;

/// <summary>
/// Unit tests for User entity email confirmation functionality.
/// </summary>
public class UserEmailConfirmationTests
{
    private User CreateValidUser()
    {
        return User.Create(
            "John",
            "Doe",
            "johndoe",
            "john.doe@example.com",
            "$2a$11$hashedpassword").Value;
    }

    [Fact]
    public void ConfirmEmail_WithUnconfirmedEmail_ShouldSucceed()
    {
        // Arrange
        var user = CreateValidUser();
        user.EmailConfirmed.Should().BeFalse();

        // Act
        var result = user.ConfirmEmail();

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public void ConfirmEmail_WithUnconfirmedEmail_ShouldRaiseDomainEvent()
    {
        // Arrange
        var user = CreateValidUser();
        user.ClearDomainEvents(); // Clear the UserRegisteredDomainEvent

        // Act
        user.ConfirmEmail();

        // Assert
        var domainEvents = user.GetDomainEvents();
        domainEvents.Should().HaveCount(1);

        var emailConfirmedEvent = domainEvents.First() as UserEmailConfirmedDomainEvent;
        emailConfirmedEvent.Should().NotBeNull();
        emailConfirmedEvent!.UserId.Should().Be(user.Id);
        emailConfirmedEvent.Email.Should().Be(user.Email.Value);
    }

    [Fact]
    public void ConfirmEmail_WhenAlreadyConfirmed_ShouldReturnFailure()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail(); // Confirm once
        user.ClearDomainEvents();

        // Act
        var result = user.ConfirmEmail(); // Try to confirm again

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Users.EmailAlreadyConfirmed");
    }

    [Fact]
    public void ConfirmEmail_WhenAlreadyConfirmed_ShouldNotRaiseDomainEvent()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.ClearDomainEvents();

        // Act
        user.ConfirmEmail();

        // Assert
        user.GetDomainEvents().Should().BeEmpty();
    }

    [Fact]
    public void ConfirmEmail_ShouldMaintainEmailValue()
    {
        // Arrange
        var user = CreateValidUser();
        var originalEmail = user.Email.Value;

        // Act
        user.ConfirmEmail();

        // Assert
        user.Email.Value.Should().Be(originalEmail);
    }

    [Fact]
    public void CanLogin_BeforeEmailConfirmation_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();

        // Act & Assert
        user.CanLogin().Should().BeFalse();
    }

    [Fact]
    public void CanLogin_AfterEmailConfirmation_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();

        // Act & Assert
        user.CanLogin().Should().BeTrue();
    }

    [Fact]
    public void CanLogin_AfterEmailConfirmationButDeactivated_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateValidUser();
        user.ConfirmEmail();
        user.Deactivate();

        // Act & Assert
        user.CanLogin().Should().BeFalse();
    }
}
