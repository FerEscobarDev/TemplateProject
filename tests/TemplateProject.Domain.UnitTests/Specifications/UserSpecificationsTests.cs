using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Specifications;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.Specifications;

/// <summary>
/// Unit tests for User specifications and the Specification pattern.
/// Tests individual specifications, composition operators, and expression tree generation.
/// </summary>
public class UserSpecificationsTests
{
    #region Test Data Helpers

    private static User CreateTestUser(
        string firstName = "John",
        string lastName = "Doe",
        string userName = "johndoe",
        string email = "john.doe@example.com",
        bool isActive = true,
        bool emailConfirmed = false,
        bool twoFactorEnabled = false,
        DateTime? createdAt = null)
    {
        var userResult = User.Create(firstName, lastName, userName, email, "hashedPassword123");
        var user = userResult.Value;

        // Use reflection to set properties since they have private setters
        var userType = typeof(User);

        if (!isActive)
        {
            user.Deactivate();
        }

        if (emailConfirmed)
        {
            user.ConfirmEmail();
        }

        if (twoFactorEnabled && emailConfirmed)
        {
            user.EnableTwoFactor("secretKey", "recoveryCodes");
        }

        if (createdAt.HasValue)
        {
            var createdAtProperty = userType.GetProperty("CreatedAt");
            createdAtProperty?.SetValue(user, createdAt.Value);
        }

        return user;
    }

    #endregion

    #region ActiveUsersSpecification Tests

    [Fact]
    public void ActiveUsersSpecification_WithActiveUser_ShouldReturnTrue()
    {
        // Arrange
        var activeUser = CreateTestUser(isActive: true);
        var specification = new ActiveUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(activeUser);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ActiveUsersSpecification_WithInactiveUser_ShouldReturnFalse()
    {
        // Arrange
        var inactiveUser = CreateTestUser(isActive: false);
        var specification = new ActiveUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(inactiveUser);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ActiveUsersSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new ActiveUsersSpecification();

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void ActiveUsersSpecification_ToExpression_ShouldBeCompilable()
    {
        // Arrange
        var specification = new ActiveUsersSpecification();
        var activeUser = CreateTestUser(isActive: true);
        var inactiveUser = CreateTestUser(isActive: false);

        // Act
        var expression = specification.ToExpression();
        var compiledExpression = expression.Compile();

        // Assert
        compiledExpression(activeUser).Should().BeTrue();
        compiledExpression(inactiveUser).Should().BeFalse();
    }

    [Fact]
    public void ActiveUsersSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "active1", isActive: true),
            CreateTestUser(userName: "inactive1", isActive: false),
            CreateTestUser(userName: "active2", isActive: true),
            CreateTestUser(userName: "inactive2", isActive: false)
        };
        var specification = new ActiveUsersSpecification();

        // Act
        var activeUsers = users.Where(specification.ToExpression().Compile()).ToList();

        // Assert
        activeUsers.Should().HaveCount(2);
        activeUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "active1", "active2" });
    }

    #endregion

    #region ConfirmedEmailUsersSpecification Tests

    [Fact]
    public void ConfirmedEmailUsersSpecification_WithConfirmedEmail_ShouldReturnTrue()
    {
        // Arrange
        var confirmedUser = CreateTestUser(emailConfirmed: true);
        var specification = new ConfirmedEmailUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(confirmedUser);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ConfirmedEmailUsersSpecification_WithUnconfirmedEmail_ShouldReturnFalse()
    {
        // Arrange
        var unconfirmedUser = CreateTestUser(emailConfirmed: false);
        var specification = new ConfirmedEmailUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(unconfirmedUser);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ConfirmedEmailUsersSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new ConfirmedEmailUsersSpecification();

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void ConfirmedEmailUsersSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "confirmed1", emailConfirmed: true),
            CreateTestUser(userName: "unconfirmed1", emailConfirmed: false),
            CreateTestUser(userName: "confirmed2", emailConfirmed: true)
        };
        var specification = new ConfirmedEmailUsersSpecification();

        // Act
        var confirmedUsers = users.Where(specification.ToExpression().Compile()).ToList();

        // Assert
        confirmedUsers.Should().HaveCount(2);
        confirmedUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "confirmed1", "confirmed2" });
    }

    #endregion

    #region TwoFactorEnabledUsersSpecification Tests

    [Fact]
    public void TwoFactorEnabledUsersSpecification_WithTwoFactorEnabled_ShouldReturnTrue()
    {
        // Arrange
        var twoFactorUser = CreateTestUser(emailConfirmed: true, twoFactorEnabled: true);
        var specification = new TwoFactorEnabledUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(twoFactorUser);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void TwoFactorEnabledUsersSpecification_WithTwoFactorDisabled_ShouldReturnFalse()
    {
        // Arrange
        var normalUser = CreateTestUser(twoFactorEnabled: false);
        var specification = new TwoFactorEnabledUsersSpecification();

        // Act
        var result = specification.IsSatisfiedBy(normalUser);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void TwoFactorEnabledUsersSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new TwoFactorEnabledUsersSpecification();

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void TwoFactorEnabledUsersSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "twofactor1", emailConfirmed: true, twoFactorEnabled: true),
            CreateTestUser(userName: "normal1", twoFactorEnabled: false),
            CreateTestUser(userName: "twofactor2", emailConfirmed: true, twoFactorEnabled: true)
        };
        var specification = new TwoFactorEnabledUsersSpecification();

        // Act
        var twoFactorUsers = users.Where(specification.ToExpression().Compile()).ToList();

        // Assert
        twoFactorUsers.Should().HaveCount(2);
        twoFactorUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "twofactor1", "twofactor2" });
    }

    #endregion

    #region UsersByEmailSpecification Tests

    [Fact]
    public void UsersByEmailSpecification_WithMatchingEmail_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(email: "test@example.com");
        var specification = new UsersByEmailSpecification("test@example.com");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersByEmailSpecification_WithNonMatchingEmail_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(email: "test@example.com");
        var specification = new UsersByEmailSpecification("other@example.com");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void UsersByEmailSpecification_WithUpperCaseEmail_ShouldNormalizeAndMatch()
    {
        // Arrange - Email value object normalizes to lowercase
        var user = CreateTestUser(email: "test@example.com");
        var specification = new UsersByEmailSpecification("TEST@EXAMPLE.COM");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersByEmailSpecification_WithMixedCaseEmail_ShouldNormalizeAndMatch()
    {
        // Arrange
        var user = CreateTestUser(email: "Test.User@Example.Com");
        var specification = new UsersByEmailSpecification("test.user@example.com");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersByEmailSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new UsersByEmailSpecification("test@example.com");

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void UsersByEmailSpecification_WithMultipleUsers_ShouldFindCorrectUser()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "user1", email: "user1@example.com"),
            CreateTestUser(userName: "user2", email: "user2@example.com"),
            CreateTestUser(userName: "user3", email: "user3@example.com")
        };
        var specification = new UsersByEmailSpecification("user2@example.com");

        // Act
        var matchingUser = users.Where(specification.ToExpression().Compile()).FirstOrDefault();

        // Assert
        matchingUser.Should().NotBeNull();
        matchingUser!.UserName.Value.Should().Be("user2");
    }

    [Theory]
    [InlineData("test@example.com", "test@example.com", true)]
    [InlineData("test@example.com", "TEST@EXAMPLE.COM", true)]
    [InlineData("test@example.com", "other@example.com", false)]
    [InlineData("user+tag@example.com", "user+tag@example.com", true)]
    public void UsersByEmailSpecification_WithVariousEmails_ShouldMatchCorrectly(
        string userEmail, string searchEmail, bool expectedMatch)
    {
        // Arrange
        var user = CreateTestUser(email: userEmail);
        var specification = new UsersByEmailSpecification(searchEmail);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().Be(expectedMatch);
    }

    #endregion

    #region UsersByUserNameSpecification Tests

    [Fact]
    public void UsersByUserNameSpecification_WithMatchingUserName_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(userName: "johndoe");
        var specification = new UsersByUserNameSpecification("johndoe");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersByUserNameSpecification_WithNonMatchingUserName_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(userName: "johndoe");
        var specification = new UsersByUserNameSpecification("janedoe");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void UsersByUserNameSpecification_IsCaseSensitive()
    {
        // Arrange
        var user = CreateTestUser(userName: "JohnDoe");
        var specification = new UsersByUserNameSpecification("johndoe");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse(); // Username is case-sensitive
    }

    [Fact]
    public void UsersByUserNameSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new UsersByUserNameSpecification("johndoe");

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void UsersByUserNameSpecification_WithMultipleUsers_ShouldFindCorrectUser()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "alice"),
            CreateTestUser(userName: "bob"),
            CreateTestUser(userName: "charlie")
        };
        var specification = new UsersByUserNameSpecification("bob");

        // Act
        var matchingUser = users.Where(specification.ToExpression().Compile()).FirstOrDefault();

        // Assert
        matchingUser.Should().NotBeNull();
        matchingUser!.UserName.Value.Should().Be("bob");
    }

    [Theory]
    [InlineData("johndoe", "johndoe", true)]
    [InlineData("johndoe", "JohnDoe", false)] // Case-sensitive
    [InlineData("john_doe", "john_doe", true)]
    [InlineData("john.doe", "john.doe", true)]
    [InlineData("johndoe123", "johndoe", false)]
    public void UsersByUserNameSpecification_WithVariousUserNames_ShouldMatchCorrectly(
        string actualUserName, string searchUserName, bool expectedMatch)
    {
        // Arrange
        var user = CreateTestUser(userName: actualUserName);
        var specification = new UsersByUserNameSpecification(searchUserName);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().Be(expectedMatch);
    }

    #endregion

    #region UsersCreatedAfterSpecification Tests

    [Fact]
    public void UsersCreatedAfterSpecification_WithUserCreatedAfterDate_ShouldReturnTrue()
    {
        // Arrange
        var cutoffDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var user = CreateTestUser(createdAt: new DateTime(2024, 6, 15, 0, 0, 0, DateTimeKind.Utc));
        var specification = new UsersCreatedAfterSpecification(cutoffDate);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersCreatedAfterSpecification_WithUserCreatedBeforeDate_ShouldReturnFalse()
    {
        // Arrange
        var cutoffDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var user = CreateTestUser(createdAt: new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc));
        var specification = new UsersCreatedAfterSpecification(cutoffDate);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void UsersCreatedAfterSpecification_WithUserCreatedExactlyOnDate_ShouldReturnTrue()
    {
        // Arrange
        var cutoffDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var user = CreateTestUser(createdAt: cutoffDate);
        var specification = new UsersCreatedAfterSpecification(cutoffDate);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue(); // >= comparison
    }

    [Fact]
    public void UsersCreatedAfterSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new UsersCreatedAfterSpecification(DateTime.UtcNow);

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void UsersCreatedAfterSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var cutoffDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var users = new[]
        {
            CreateTestUser(userName: "old1", createdAt: new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTestUser(userName: "new1", createdAt: new DateTime(2024, 7, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTestUser(userName: "old2", createdAt: new DateTime(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTestUser(userName: "new2", createdAt: new DateTime(2024, 8, 1, 0, 0, 0, DateTimeKind.Utc))
        };
        var specification = new UsersCreatedAfterSpecification(cutoffDate);

        // Act
        var recentUsers = users.Where(specification.ToExpression().Compile()).ToList();

        // Assert
        recentUsers.Should().HaveCount(2);
        recentUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "new1", "new2" });
    }

    [Theory]
    [InlineData("2024-01-01", "2024-06-01", true)]
    [InlineData("2024-06-01", "2024-01-01", false)]
    [InlineData("2024-06-01", "2024-06-01", true)]
    public void UsersCreatedAfterSpecification_WithVariousDates_ShouldMatchCorrectly(
        string cutoffDateStr, string createdAtStr, bool expectedMatch)
    {
        // Arrange
        var cutoffDate = DateTime.Parse(cutoffDateStr, null, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);
        var createdAt = DateTime.Parse(createdAtStr, null, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);
        var user = CreateTestUser(createdAt: createdAt);
        var specification = new UsersCreatedAfterSpecification(cutoffDate);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().Be(expectedMatch);
    }

    #endregion

    #region UsersWithNameContainingSpecification Tests

    [Fact]
    public void UsersWithNameContainingSpecification_WithMatchingFirstName_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(firstName: "John", lastName: "Doe");
        var specification = new UsersWithNameContainingSpecification("john");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersWithNameContainingSpecification_WithMatchingLastName_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(firstName: "John", lastName: "Doe");
        var specification = new UsersWithNameContainingSpecification("doe");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersWithNameContainingSpecification_WithPartialMatch_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(firstName: "Jonathan", lastName: "Smith");
        var specification = new UsersWithNameContainingSpecification("jon");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersWithNameContainingSpecification_WithNoMatch_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(firstName: "John", lastName: "Doe");
        var specification = new UsersWithNameContainingSpecification("alice");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void UsersWithNameContainingSpecification_IsCaseInsensitive()
    {
        // Arrange
        var user = CreateTestUser(firstName: "John", lastName: "Doe");
        var specification = new UsersWithNameContainingSpecification("JOHN");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UsersWithNameContainingSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var specification = new UsersWithNameContainingSpecification("test");

        // Act
        var expression = specification.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void UsersWithNameContainingSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(firstName: "Alice", lastName: "Anderson", userName: "alice"),
            CreateTestUser(firstName: "Bob", lastName: "Brown", userName: "bob"),
            CreateTestUser(firstName: "Alice", lastName: "Cooper", userName: "cooper"),
            CreateTestUser(firstName: "David", lastName: "Davis", userName: "david")
        };
        var specification = new UsersWithNameContainingSpecification("alice");

        // Act
        var matchingUsers = users.Where(specification.ToExpression().Compile()).ToList();

        // Assert
        matchingUsers.Should().HaveCount(2);
        matchingUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "alice", "cooper" });
    }

    [Theory]
    [InlineData("John", "Doe", "john", true)]
    [InlineData("John", "Doe", "doe", true)]
    [InlineData("John", "Doe", "JOH", true)]
    [InlineData("John", "Doe", "Do", true)]
    [InlineData("John", "Doe", "alice", false)]
    [InlineData("Jonathan", "Smith", "jon", true)]
    [InlineData("Jonathan", "Smith", "nathan", true)]
    public void UsersWithNameContainingSpecification_WithVariousNames_ShouldMatchCorrectly(
        string firstName, string lastName, string searchTerm, bool expectedMatch)
    {
        // Arrange
        var user = CreateTestUser(firstName: firstName, lastName: lastName);
        var specification = new UsersWithNameContainingSpecification(searchTerm);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().Be(expectedMatch);
    }

    #endregion

    #region Specification Composition - AND Operator Tests

    [Fact]
    public void AndSpecification_WithBothSpecificationsSatisfied_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void AndSpecification_WithFirstSpecificationNotSatisfied_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: true);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void AndSpecification_WithSecondSpecificationNotSatisfied_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: false);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void AndSpecification_WithNeitherSpecificationSatisfied_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: false);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void AndSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var expression = composedSpec.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void AndSpecification_WithThreeSpecifications_ShouldComposeCorrectly()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: false);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var notTwoFactorSpec = !new TwoFactorEnabledUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec & notTwoFactorSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void AndSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "user1", isActive: true, emailConfirmed: true),
            CreateTestUser(userName: "user2", isActive: false, emailConfirmed: true),
            CreateTestUser(userName: "user3", isActive: true, emailConfirmed: false),
            CreateTestUser(userName: "user4", isActive: false, emailConfirmed: false)
        };
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var matchingUsers = users.Where(composedSpec.ToExpression().Compile()).ToList();

        // Assert
        matchingUsers.Should().HaveCount(1);
        matchingUsers[0].UserName.Value.Should().Be("user1");
    }

    #endregion

    #region Specification Composition - OR Operator Tests

    [Fact]
    public void OrSpecification_WithBothSpecificationsSatisfied_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OrSpecification_WithOnlyFirstSpecificationSatisfied_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: false);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OrSpecification_WithOnlySecondSpecificationSatisfied_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: true);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OrSpecification_WithNeitherSpecificationSatisfied_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: false);
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void OrSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var expression = composedSpec.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void OrSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "user1", isActive: true, emailConfirmed: true),
            CreateTestUser(userName: "user2", isActive: false, emailConfirmed: true),
            CreateTestUser(userName: "user3", isActive: true, emailConfirmed: false),
            CreateTestUser(userName: "user4", isActive: false, emailConfirmed: false)
        };
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var matchingUsers = users.Where(composedSpec.ToExpression().Compile()).ToList();

        // Assert
        matchingUsers.Should().HaveCount(3);
        matchingUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "user1", "user2", "user3" });
    }

    #endregion

    #region Specification Composition - NOT Operator Tests

    [Fact]
    public void NotSpecification_WithSpecificationSatisfied_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true);
        var activeSpec = new ActiveUsersSpecification();
        var notActiveSpec = !activeSpec;

        // Act
        var result = notActiveSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void NotSpecification_WithSpecificationNotSatisfied_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: false);
        var activeSpec = new ActiveUsersSpecification();
        var notActiveSpec = !activeSpec;

        // Act
        var result = notActiveSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void NotSpecification_ToExpression_ShouldReturnValidExpression()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var notActiveSpec = !activeSpec;

        // Act
        var expression = notActiveSpec.ToExpression();

        // Assert
        expression.Should().NotBeNull();
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void NotSpecification_WithEmailConfirmed_ShouldInvertLogic()
    {
        // Arrange
        var confirmedUser = CreateTestUser(emailConfirmed: true);
        var unconfirmedUser = CreateTestUser(emailConfirmed: false);
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var notConfirmedSpec = !confirmedSpec;

        // Act & Assert
        notConfirmedSpec.IsSatisfiedBy(confirmedUser).Should().BeFalse();
        notConfirmedSpec.IsSatisfiedBy(unconfirmedUser).Should().BeTrue();
    }

    [Fact]
    public void NotSpecification_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "active1", isActive: true),
            CreateTestUser(userName: "active2", isActive: true),
            CreateTestUser(userName: "inactive1", isActive: false),
            CreateTestUser(userName: "inactive2", isActive: false)
        };
        var activeSpec = new ActiveUsersSpecification();
        var notActiveSpec = !activeSpec;

        // Act
        var inactiveUsers = users.Where(notActiveSpec.ToExpression().Compile()).ToList();

        // Assert
        inactiveUsers.Should().HaveCount(2);
        inactiveUsers.Select(u => u.UserName.Value).Should().Contain(new[] { "inactive1", "inactive2" });
    }

    [Fact]
    public void NotSpecification_DoubleNegation_ShouldReturnToOriginal()
    {
        // Arrange
        var user = CreateTestUser(isActive: true);
        var activeSpec = new ActiveUsersSpecification();
        var doubleNegatedSpec = !!activeSpec;

        // Act
        var result = doubleNegatedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Complex Composition Tests

    [Fact]
    public void ComplexComposition_AndWithOr_ShouldEvaluateCorrectly()
    {
        // Arrange - (Active AND EmailConfirmed) OR TwoFactorEnabled
        var user1 = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: false);
        var user2 = CreateTestUser(isActive: false, emailConfirmed: true, twoFactorEnabled: true);
        var user3 = CreateTestUser(isActive: false, emailConfirmed: false, twoFactorEnabled: false);

        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var twoFactorSpec = new TwoFactorEnabledUsersSpecification();
        var composedSpec = (activeSpec & confirmedSpec) | twoFactorSpec;

        // Act & Assert
        composedSpec.IsSatisfiedBy(user1).Should().BeTrue(); // Active AND Confirmed
        composedSpec.IsSatisfiedBy(user2).Should().BeTrue(); // TwoFactor enabled (requires confirmed email)
        composedSpec.IsSatisfiedBy(user3).Should().BeFalse(); // None satisfied
    }

    [Fact]
    public void ComplexComposition_OrWithAnd_ShouldEvaluateCorrectly()
    {
        // Arrange - Active OR (EmailConfirmed AND TwoFactorEnabled)
        var user1 = CreateTestUser(isActive: true, emailConfirmed: false, twoFactorEnabled: false);
        var user2 = CreateTestUser(isActive: false, emailConfirmed: true, twoFactorEnabled: true);
        var user3 = CreateTestUser(isActive: false, emailConfirmed: true, twoFactorEnabled: false);

        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var twoFactorSpec = new TwoFactorEnabledUsersSpecification();
        var composedSpec = activeSpec | (confirmedSpec & twoFactorSpec);

        // Act & Assert
        composedSpec.IsSatisfiedBy(user1).Should().BeTrue(); // Active
        composedSpec.IsSatisfiedBy(user2).Should().BeTrue(); // Confirmed AND TwoFactor
        composedSpec.IsSatisfiedBy(user3).Should().BeFalse(); // Active=false, TwoFactor=false
    }

    [Fact]
    public void ComplexComposition_NotWithAnd_ShouldEvaluateCorrectly()
    {
        // Arrange - Active AND NOT EmailConfirmed
        var user1 = CreateTestUser(isActive: true, emailConfirmed: false);
        var user2 = CreateTestUser(isActive: true, emailConfirmed: true);
        var user3 = CreateTestUser(isActive: false, emailConfirmed: false);

        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & !confirmedSpec;

        // Act & Assert
        composedSpec.IsSatisfiedBy(user1).Should().BeTrue(); // Active AND NOT Confirmed
        composedSpec.IsSatisfiedBy(user2).Should().BeFalse(); // EmailConfirmed = true
        composedSpec.IsSatisfiedBy(user3).Should().BeFalse(); // Not active
    }

    [Fact]
    public void ComplexComposition_AndOrNot_ShouldHandleMultipleOperators()
    {
        // Arrange - (Active AND EmailConfirmed) AND NOT TwoFactorEnabled
        var user1 = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: false);
        var user2 = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: true);
        var user3 = CreateTestUser(isActive: false, emailConfirmed: true, twoFactorEnabled: false);

        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var twoFactorSpec = new TwoFactorEnabledUsersSpecification();
        var composedSpec = (activeSpec & confirmedSpec) & !twoFactorSpec;

        // Act & Assert
        composedSpec.IsSatisfiedBy(user1).Should().BeTrue(); // All conditions met
        composedSpec.IsSatisfiedBy(user2).Should().BeFalse(); // TwoFactor enabled
        composedSpec.IsSatisfiedBy(user3).Should().BeFalse(); // Not active
    }

    [Fact]
    public void ComplexComposition_WithParameterizedSpecifications_ShouldWorkCorrectly()
    {
        // Arrange - (Active AND EmailByEmail) OR UserNameByUserName
        var user1 = CreateTestUser(isActive: true, email: "test@example.com", userName: "johndoe");
        var user2 = CreateTestUser(isActive: false, email: "other@example.com", userName: "testuser");

        var activeSpec = new ActiveUsersSpecification();
        var emailSpec = new UsersByEmailSpecification("test@example.com");
        var userNameSpec = new UsersByUserNameSpecification("testuser");
        var composedSpec = (activeSpec & emailSpec) | userNameSpec;

        // Act & Assert
        composedSpec.IsSatisfiedBy(user1).Should().BeTrue(); // Active AND correct email
        composedSpec.IsSatisfiedBy(user2).Should().BeTrue(); // Correct username
    }

    #endregion

    #region CommonUserSpecifications Tests

    [Fact]
    public void ActiveAndConfirmed_WithActiveAndConfirmedUser_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true);

        // Act
        var result = CommonUserSpecifications.ActiveAndConfirmed.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ActiveAndConfirmed_WithInactiveUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: true);

        // Act
        var result = CommonUserSpecifications.ActiveAndConfirmed.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ActiveAndConfirmed_WithUnconfirmedEmail_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: false);

        // Act
        var result = CommonUserSpecifications.ActiveAndConfirmed.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void CanLogin_WithActiveAndConfirmedUser_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true);

        // Act
        var result = CommonUserSpecifications.CanLogin.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void CanLogin_WithInactiveUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: true);

        // Act
        var result = CommonUserSpecifications.CanLogin.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void CanLogin_WithUnconfirmedEmail_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: false);

        // Act
        var result = CommonUserSpecifications.CanLogin.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ReadyForTwoFactor_WithActiveConfirmedAndNoTwoFactor_ShouldReturnTrue()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: false);

        // Act
        var result = CommonUserSpecifications.ReadyForTwoFactor.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ReadyForTwoFactor_WithTwoFactorAlreadyEnabled_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: true, twoFactorEnabled: true);

        // Act
        var result = CommonUserSpecifications.ReadyForTwoFactor.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ReadyForTwoFactor_WithInactiveUser_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: false, emailConfirmed: true, twoFactorEnabled: false);

        // Act
        var result = CommonUserSpecifications.ReadyForTwoFactor.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ReadyForTwoFactor_WithUnconfirmedEmail_ShouldReturnFalse()
    {
        // Arrange
        var user = CreateTestUser(isActive: true, emailConfirmed: false, twoFactorEnabled: false);

        // Act
        var result = CommonUserSpecifications.ReadyForTwoFactor.IsSatisfiedBy(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void CommonSpecifications_WithMultipleUsers_ShouldFilterCorrectly()
    {
        // Arrange
        var users = new[]
        {
            CreateTestUser(userName: "ready", isActive: true, emailConfirmed: true, twoFactorEnabled: false),
            CreateTestUser(userName: "has2fa", isActive: true, emailConfirmed: true, twoFactorEnabled: true),
            CreateTestUser(userName: "notconfirmed", isActive: true, emailConfirmed: false, twoFactorEnabled: false),
            CreateTestUser(userName: "inactive", isActive: false, emailConfirmed: true, twoFactorEnabled: false)
        };

        // Act
        var readyForTwoFactor = users.Where(CommonUserSpecifications.ReadyForTwoFactor.ToExpression().Compile()).ToList();
        var canLogin = users.Where(CommonUserSpecifications.CanLogin.ToExpression().Compile()).ToList();
        var activeAndConfirmed = users.Where(CommonUserSpecifications.ActiveAndConfirmed.ToExpression().Compile()).ToList();

        // Assert
        readyForTwoFactor.Should().HaveCount(1);
        readyForTwoFactor[0].UserName.Value.Should().Be("ready");

        canLogin.Should().HaveCount(2);
        canLogin.Select(u => u.UserName.Value).Should().Contain(new[] { "ready", "has2fa" });

        activeAndConfirmed.Should().HaveCount(2);
        activeAndConfirmed.Select(u => u.UserName.Value).Should().Contain(new[] { "ready", "has2fa" });
    }

    #endregion

    #region Expression Tree and Parameter Replacement Tests

    [Fact]
    public void ExpressionTree_AndComposition_ShouldHaveSingleParameter()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec & confirmedSpec;

        // Act
        var expression = composedSpec.ToExpression();

        // Assert
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void ExpressionTree_OrComposition_ShouldHaveSingleParameter()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var confirmedSpec = new ConfirmedEmailUsersSpecification();
        var composedSpec = activeSpec | confirmedSpec;

        // Act
        var expression = composedSpec.ToExpression();

        // Assert
        expression.Parameters.Should().HaveCount(1);
    }

    [Fact]
    public void ExpressionTree_NotComposition_ShouldPreserveParameter()
    {
        // Arrange
        var activeSpec = new ActiveUsersSpecification();
        var notActiveSpec = !activeSpec;

        // Act
        var originalExpression = activeSpec.ToExpression();
        var notExpression = notActiveSpec.ToExpression();

        // Assert
        notExpression.Parameters.Should().HaveCount(1);
        notExpression.Parameters[0].Type.Should().Be(originalExpression.Parameters[0].Type);
    }

    [Fact]
    public void ExpressionTree_ComplexComposition_ShouldMaintainSingleParameter()
    {
        // Arrange
        var spec1 = new ActiveUsersSpecification();
        var spec2 = new ConfirmedEmailUsersSpecification();
        var spec3 = new TwoFactorEnabledUsersSpecification();
        var complexSpec = (spec1 & spec2) | !spec3;

        // Act
        var expression = complexSpec.ToExpression();

        // Assert
        expression.Parameters.Should().HaveCount(1);
        expression.Parameters[0].Type.Should().Be(typeof(User));
    }

    [Fact]
    public void ImplicitConversion_SpecificationToExpression_ShouldWork()
    {
        // Arrange
        var specification = new ActiveUsersSpecification();
        var users = new[]
        {
            CreateTestUser(isActive: true),
            CreateTestUser(isActive: false)
        };

        // Act - Implicit conversion to Expression<Func<User, bool>>
        System.Linq.Expressions.Expression<Func<User, bool>> expression = specification;
        var activeUsers = users.Where(expression.Compile()).ToList();

        // Assert
        expression.Should().NotBeNull();
        activeUsers.Should().HaveCount(1);
    }

    [Fact]
    public void ExpressionTree_WithMultipleCompositions_ShouldBeCompilable()
    {
        // Arrange
        var spec1 = new ActiveUsersSpecification();
        var spec2 = new ConfirmedEmailUsersSpecification();
        var spec3 = new TwoFactorEnabledUsersSpecification();
        var complexSpec = (spec1 & spec2) | (spec3 & !spec1);

        var users = new[]
        {
            CreateTestUser(userName: "user1", isActive: true, emailConfirmed: true, twoFactorEnabled: false),
            CreateTestUser(userName: "user2", isActive: false, emailConfirmed: false, twoFactorEnabled: true),
            CreateTestUser(userName: "user3", isActive: true, emailConfirmed: false, twoFactorEnabled: false)
        };

        // Act
        var expression = complexSpec.ToExpression();
        var compiledExpression = expression.Compile();
        var matchingUsers = users.Where(compiledExpression).ToList();

        // Assert
        expression.Should().NotBeNull();
        compiledExpression.Should().NotBeNull();
        matchingUsers.Should().NotBeNull();
    }

    #endregion

    #region Edge Cases and Boundary Conditions

    [Fact]
    public void Specification_WithNullSearchTerm_ShouldHandleGracefully()
    {
        // This test documents behavior - specifications should handle null gracefully
        // In this case, UsersByEmailSpecification normalizes to lowercase which would throw
        // This is expected behavior - null emails should be validated before reaching specification

        // Arrange & Act
        Action act = () => new UsersByEmailSpecification(null!);

        // Assert
        act.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void Specification_WithEmptySearchTerm_ShouldWork()
    {
        // Arrange
        var user = CreateTestUser(email: "test@example.com");
        var specification = new UsersWithNameContainingSpecification("");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        // Empty string contains in any string is true
        result.Should().BeTrue();
    }

    [Fact]
    public void Specification_WithVeryLongSearchTerm_ShouldWork()
    {
        // Arrange - PersonName has max length of 50, so use that limit
        var longName = new string('a', 50);
        var user = CreateTestUser(firstName: longName);
        var specification = new UsersWithNameContainingSpecification(longName);

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Specification_WithSpecialCharactersInSearchTerm_ShouldWork()
    {
        // Arrange
        var user = CreateTestUser(firstName: "O'Brien", lastName: "Smith");
        var specification = new UsersWithNameContainingSpecification("O'Brien");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Specification_WithUnicodeCharacters_ShouldWork()
    {
        // Arrange
        var user = CreateTestUser(firstName: "José", lastName: "García");
        var specification = new UsersWithNameContainingSpecification("josé");

        // Act
        var result = specification.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Specification_WithMinMaxDateTime_ShouldWork()
    {
        // Arrange
        var userMin = CreateTestUser(createdAt: DateTime.MinValue);
        var userMax = CreateTestUser(createdAt: DateTime.MaxValue);
        var specificationMin = new UsersCreatedAfterSpecification(DateTime.MinValue);
        var specificationMax = new UsersCreatedAfterSpecification(DateTime.MaxValue);

        // Act & Assert
        specificationMin.IsSatisfiedBy(userMin).Should().BeTrue();
        specificationMin.IsSatisfiedBy(userMax).Should().BeTrue();
        specificationMax.IsSatisfiedBy(userMin).Should().BeFalse();
        specificationMax.IsSatisfiedBy(userMax).Should().BeTrue();
    }

    [Fact]
    public void Specification_CompositionWithSameSpecificationTwice_ShouldWork()
    {
        // Arrange
        var user = CreateTestUser(isActive: true);
        var activeSpec = new ActiveUsersSpecification();
        var composedSpec = activeSpec & activeSpec; // AND with itself

        // Act
        var result = composedSpec.IsSatisfiedBy(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Specification_LargeCollectionPerformance_ShouldBeEfficient()
    {
        // Arrange - Create 1000 users
        var users = Enumerable.Range(1, 1000)
            .Select(i => CreateTestUser(
                userName: $"user{i}",
                isActive: i % 2 == 0,
                emailConfirmed: i % 3 == 0))
            .ToList();

        var specification = CommonUserSpecifications.ActiveAndConfirmed;

        // Act
        var startTime = DateTime.UtcNow;
        var matchingUsers = users.Where(specification.ToExpression().Compile()).ToList();
        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        matchingUsers.Should().NotBeNull();
        elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1)); // Should be very fast
        matchingUsers.Should().OnlyContain(u => u.IsActive && u.EmailConfirmed);
    }

    #endregion
}
