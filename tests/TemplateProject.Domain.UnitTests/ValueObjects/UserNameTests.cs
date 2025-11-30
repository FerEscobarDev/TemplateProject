using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.ValueObjects;

/// <summary>
/// Unit tests for the UserName value object.
/// Tests validation rules, character restrictions, length constraints, and value object equality semantics.
/// </summary>
public class UserNameTests
{
    #region Create - Success Cases

    [Fact]
    public void Create_WithValidUserName_ShouldReturnSuccess()
    {
        // Arrange
        var validUserName = "testuser";

        // Act
        var result = UserName.Create(validUserName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("testuser");
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("user123")]
    [InlineData("test_user")]
    [InlineData("test-user")]
    [InlineData("test.user")]
    [InlineData("user_name_123")]
    [InlineData("Test-User.123")]
    [InlineData("USER")]
    [InlineData("user")]
    [InlineData("123")]
    [InlineData("abc123def456ghi789jkl012mno345")]
    public void Create_WithVariousValidFormats_ShouldReturnSuccess(string userName)
    {
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(userName);
    }

    [Fact]
    public void Create_WithMinimumLength_ShouldSucceed()
    {
        // Arrange - 3 characters (minimum)
        var userName = "abc";

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("abc");
    }

    [Fact]
    public void Create_WithMaximumLength_ShouldSucceed()
    {
        // Arrange - 30 characters (maximum)
        var userName = new string('a', 30);

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Length.Should().Be(30);
    }

    [Fact]
    public void Create_WithLeadingAndTrailingWhitespace_ShouldTrimAndSucceed()
    {
        // Arrange
        var userNameWithSpaces = "  testuser  ";

        // Act
        var result = UserName.Create(userNameWithSpaces);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("testuser");
    }

    [Theory]
    [InlineData("a.b.c")]
    [InlineData("a-b-c")]
    [InlineData("a_b_c")]
    [InlineData("a.b-c_d")]
    public void Create_WithAllowedSpecialCharacters_ShouldSucceed(string userName)
    {
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(userName);
    }

    [Fact]
    public void Create_PreservesOriginalCase()
    {
        // Arrange
        var mixedCaseUserName = "TestUser123";

        // Act
        var result = UserName.Create(mixedCaseUserName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("TestUser123");
    }

    #endregion

    #region Create - Failure Cases

    [Fact]
    public void Create_WithNullUserName_ShouldReturnFailure()
    {
        // Act
        var result = UserName.Create(null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.Empty());
    }

    [Fact]
    public void Create_WithEmptyUserName_ShouldReturnFailure()
    {
        // Act
        var result = UserName.Create("");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.Empty());
    }

    [Fact]
    public void Create_WithWhitespaceUserName_ShouldReturnFailure()
    {
        // Act
        var result = UserName.Create("   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.Empty());
    }

    [Fact]
    public void Create_WithUserNameTooShort_ShouldReturnFailure()
    {
        // Arrange - 2 characters (below minimum of 3)
        var tooShortUserName = "ab";

        // Act
        var result = UserName.Create(tooShortUserName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.TooShort());
    }

    [Fact]
    public void Create_WithUserNameTooLong_ShouldReturnFailure()
    {
        // Arrange - 31 characters (exceeds maximum of 30)
        var tooLongUserName = new string('a', 31);

        // Act
        var result = UserName.Create(tooLongUserName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.TooLong());
    }

    [Theory]
    [InlineData("test user")]
    [InlineData("test@user")]
    [InlineData("test#user")]
    [InlineData("test$user")]
    [InlineData("test%user")]
    [InlineData("test&user")]
    [InlineData("test*user")]
    [InlineData("test+user")]
    [InlineData("test=user")]
    [InlineData("test!user")]
    [InlineData("test?user")]
    [InlineData("test/user")]
    [InlineData("test\\user")]
    [InlineData("test|user")]
    [InlineData("test<user")]
    [InlineData("test>user")]
    [InlineData("test[user")]
    [InlineData("test]user")]
    [InlineData("test{user")]
    [InlineData("test}user")]
    [InlineData("test(user")]
    [InlineData("test)user")]
    [InlineData("test'user")]
    [InlineData("test\"user")]
    [InlineData("test,user")]
    [InlineData("test;user")]
    [InlineData("test:user")]
    public void Create_WithInvalidCharacters_ShouldReturnFailure(string invalidUserName)
    {
        // Act
        var result = UserName.Create(invalidUserName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.Invalid());
    }

    [Theory]
    [InlineData("user@domain.com")] // Email-like format
    [InlineData("test user name")] // Multiple spaces
    [InlineData("user\nname")] // Newline
    [InlineData("user\tname")] // Tab
    public void Create_WithInvalidFormat_ShouldReturnFailure(string invalidUserName)
    {
        // Act
        var result = UserName.Create(invalidUserName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.Invalid());
    }

    #endregion

    #region Boundary Testing

    [Fact]
    public void Create_WithExactly3Characters_ShouldSucceed()
    {
        // Arrange
        var userName = "abc";

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithExactly30Characters_ShouldSucceed()
    {
        // Arrange - Create exactly 30 characters
        var userName = new string('a', 30);

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Length.Should().Be(30);
    }

    [Fact]
    public void Create_AfterTrimming_MeetsMinimumLength_ShouldSucceed()
    {
        // Arrange - "abc" after trimming spaces
        var userName = "   abc   ";

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("abc");
    }

    [Fact]
    public void Create_AfterTrimming_BelowMinimumLength_ShouldFail()
    {
        // Arrange - "ab" after trimming spaces (below minimum of 3)
        var userName = "   ab   ";

        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.UserName.TooShort());
    }

    #endregion

    #region Value Object Equality

    [Fact]
    public void Equals_WithSameUserNameValue_ShouldReturnTrue()
    {
        // Arrange
        var userName1 = UserName.Create("testuser").Value;
        var userName2 = UserName.Create("testuser").Value;

        // Act & Assert
        userName1.Equals(userName2).Should().BeTrue();
        (userName1 == userName2).Should().BeTrue();
        (userName1 != userName2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentUserNameValues_ShouldReturnFalse()
    {
        // Arrange
        var userName1 = UserName.Create("testuser1").Value;
        var userName2 = UserName.Create("testuser2").Value;

        // Act & Assert
        userName1.Equals(userName2).Should().BeFalse();
        (userName1 == userName2).Should().BeFalse();
        (userName1 != userName2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentCase_ShouldReturnFalse()
    {
        // Arrange - UserName preserves case, so different cases are different values
        var userName1 = UserName.Create("TestUser").Value;
        var userName2 = UserName.Create("testuser").Value;

        // Act & Assert
        userName1.Equals(userName2).Should().BeFalse();
        (userName1 == userName2).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameUserNameValue_ShouldReturnSameHashCode()
    {
        // Arrange
        var userName1 = UserName.Create("testuser").Value;
        var userName2 = UserName.Create("testuser").Value;

        // Act & Assert
        userName1.GetHashCode().Should().Be(userName2.GetHashCode());
    }

    #endregion

    #region Implicit Conversion and ToString

    [Fact]
    public void ImplicitConversion_ToString_ShouldReturnValue()
    {
        // Arrange
        var userName = UserName.Create("testuser").Value;

        // Act
        string userNameString = userName;

        // Assert
        userNameString.Should().Be("testuser");
    }

    [Fact]
    public void ToString_ShouldReturnUserNameValue()
    {
        // Arrange
        var userName = UserName.Create("testuser").Value;

        // Act
        var result = userName.ToString();

        // Assert
        result.Should().Be("testuser");
    }

    #endregion

    #region Regex Pattern Validation

    [Theory]
    [InlineData("a1b2c3")]
    [InlineData("abc123")]
    [InlineData("123abc")]
    [InlineData("111")]
    public void Create_WithAlphanumericCombinations_ShouldSucceed(string userName)
    {
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("user.name")]
    [InlineData("user-name")]
    [InlineData("user_name")]
    [InlineData("user.name-test_123")]
    public void Create_WithAllAllowedSpecialChars_ShouldSucceed(string userName)
    {
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Immutability

    [Fact]
    public void UserName_ShouldBeImmutable()
    {
        // Arrange
        var originalUserName = "testuser";
        var userName = UserName.Create(originalUserName).Value;

        // Act - Attempting to get the Value property multiple times
        var value1 = userName.Value;
        var value2 = userName.Value;

        // Assert - Should always return the same value
        value1.Should().Be(value2);
        value1.Should().Be("testuser");
    }

    #endregion

    #region Value Object Semantics

    [Fact]
    public void UserName_ShouldHaveValueSemantics()
    {
        // Arrange
        var userName1 = UserName.Create("testuser").Value;
        var userName2 = UserName.Create("testuser").Value;

        // Assert - Different instances with same value should be equal
        userName1.Should().NotBeSameAs(userName2); // Different references
        userName1.Should().Be(userName2); // But equal values
    }

    [Fact]
    public void UserName_InCollection_ShouldWorkCorrectlyWithHashSet()
    {
        // Arrange
        var userName1 = UserName.Create("user1").Value;
        var userName2 = UserName.Create("user2").Value;
        var userName3 = UserName.Create("user1").Value; // Same as userName1

        var userNameSet = new HashSet<UserName> { userName1, userName2 };

        // Act & Assert
        userNameSet.Should().Contain(userName1);
        userNameSet.Should().Contain(userName2);
        userNameSet.Should().Contain(userName3); // Should find it
        userNameSet.Count.Should().Be(2); // Should not add duplicate
    }

    [Fact]
    public void UserName_InCollection_ShouldWorkCorrectlyAsDictionaryKey()
    {
        // Arrange
        var userName1 = UserName.Create("testuser").Value;
        var userName2 = UserName.Create("testuser").Value;

        var dictionary = new Dictionary<UserName, string>
        {
            [userName1] = "Value1"
        };

        // Act & Assert
        dictionary.ContainsKey(userName2).Should().BeTrue();
        dictionary[userName2].Should().Be("Value1");
    }

    #endregion

    #region Edge Cases and Business Rules

    [Theory]
    [InlineData("a-b")]
    [InlineData("a.b")]
    [InlineData("a_b")]
    public void Create_WithMinLengthAndSpecialChars_ShouldSucceed(string userName)
    {
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithOnlyNumbers_ShouldSucceed()
    {
        // Arrange
        var numericUserName = "123456";

        // Act
        var result = UserName.Create(numericUserName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithOnlyLetters_ShouldSucceed()
    {
        // Arrange
        var letterUserName = "abcdef";

        // Act
        var result = UserName.Create(letterUserName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("user...name")] // Multiple consecutive dots
    [InlineData("user---name")] // Multiple consecutive hyphens
    [InlineData("user___name")] // Multiple consecutive underscores
    public void Create_WithConsecutiveSpecialCharacters_ShouldSucceed(string userName)
    {
        // Note: Current regex allows consecutive special characters
        // Act
        var result = UserName.Create(userName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion
}
