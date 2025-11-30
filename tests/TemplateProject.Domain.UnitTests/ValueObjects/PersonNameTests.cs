using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.ValueObjects;

/// <summary>
/// Unit tests for the PersonName value object.
/// Tests validation rules for first and last names, full name composition, and value object equality semantics.
/// </summary>
public class PersonNameTests
{
    #region Create - Success Cases

    [Fact]
    public void Create_WithValidFirstAndLastName_ShouldReturnSuccess()
    {
        // Arrange
        var firstName = "John";
        var lastName = "Doe";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Should().Be("John");
        result.Value.LastName.Should().Be("Doe");
    }

    [Theory]
    [InlineData("John", "Doe")]
    [InlineData("Maria", "Garcia")]
    [InlineData("李", "明")] // Chinese characters
    [InlineData("José", "García")] // Spanish with accents
    [InlineData("Søren", "Kierkegaard")] // Scandinavian characters
    [InlineData("François", "Müller")] // Mixed European characters
    [InlineData("A", "B")] // Single character names
    public void Create_WithVariousValidNames_ShouldReturnSuccess(string firstName, string lastName)
    {
        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Should().Be(firstName);
        result.Value.LastName.Should().Be(lastName);
    }

    [Fact]
    public void Create_WithLeadingAndTrailingWhitespace_ShouldTrimAndSucceed()
    {
        // Arrange
        var firstName = "  John  ";
        var lastName = "  Doe  ";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Should().Be("John");
        result.Value.LastName.Should().Be("Doe");
    }

    [Fact]
    public void Create_WithMaximumLengthFirstName_ShouldSucceed()
    {
        // Arrange - 50 characters (maximum)
        var firstName = new string('A', 50);
        var lastName = "Doe";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithMaximumLengthLastName_ShouldSucceed()
    {
        // Arrange - 50 characters (maximum)
        var firstName = "John";
        var lastName = new string('D', 50);

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LastName.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithBothNamesAtMaximumLength_ShouldSucceed()
    {
        // Arrange
        var firstName = new string('J', 50);
        var lastName = new string('D', 50);

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Length.Should().Be(50);
        result.Value.LastName.Length.Should().Be(50);
    }

    [Theory]
    [InlineData("Mary Jane", "Watson")]
    [InlineData("Jean-Luc", "Picard")]
    [InlineData("O'Brien", "Smith")]
    [InlineData("Van Der Berg", "Johnson")]
    public void Create_WithNamesContainingSpacesAndSpecialChars_ShouldSucceed(string firstName, string lastName)
    {
        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Create - Failure Cases - First Name

    [Fact]
    public void Create_WithNullFirstName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create(null, "Doe");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_WithEmptyFirstName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create("", "Doe");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceFirstName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create("   ", "Doe");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_WithFirstNameExceedingMaxLength_ShouldReturnFailure()
    {
        // Arrange - 51 characters (exceeds 50 max)
        var firstName = new string('A', 51);
        var lastName = "Doe";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameTooLong());
    }

    #endregion

    #region Create - Failure Cases - Last Name

    [Fact]
    public void Create_WithNullLastName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create("John", null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.LastNameEmpty());
    }

    [Fact]
    public void Create_WithEmptyLastName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create("John", "");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.LastNameEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceLastName_ShouldReturnFailure()
    {
        // Act
        var result = PersonName.Create("John", "   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.LastNameEmpty());
    }

    [Fact]
    public void Create_WithLastNameExceedingMaxLength_ShouldReturnFailure()
    {
        // Arrange - 51 characters (exceeds 50 max)
        var firstName = "John";
        var lastName = new string('D', 51);

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.LastNameTooLong());
    }

    #endregion

    #region Create - Failure Cases - Both Names

    [Fact]
    public void Create_WithBothNamesNull_ShouldReturnFirstNameEmptyError()
    {
        // Note: Validation is performed in order (FirstName first)
        // Act
        var result = PersonName.Create(null, null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_WithBothNamesEmpty_ShouldReturnFirstNameEmptyError()
    {
        // Act
        var result = PersonName.Create("", "");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_WithBothNamesExceedingMaxLength_ShouldReturnFirstNameTooLongError()
    {
        // Note: Validation stops at first error
        // Arrange
        var firstName = new string('J', 51);
        var lastName = new string('D', 51);

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameTooLong());
    }

    #endregion

    #region GetFullName

    [Fact]
    public void GetFullName_ShouldReturnFirstNameAndLastNameSeparatedBySpace()
    {
        // Arrange
        var personName = PersonName.Create("John", "Doe").Value;

        // Act
        var fullName = personName.GetFullName();

        // Assert
        fullName.Should().Be("John Doe");
    }

    [Theory]
    [InlineData("Mary", "Jane", "Mary Jane")]
    [InlineData("Jean-Luc", "Picard", "Jean-Luc Picard")]
    [InlineData("Van Der Berg", "Smith", "Van Der Berg Smith")]
    [InlineData("José", "García", "José García")]
    public void GetFullName_WithVariousNames_ShouldReturnCorrectFormat(string firstName, string lastName, string expectedFullName)
    {
        // Arrange
        var personName = PersonName.Create(firstName, lastName).Value;

        // Act
        var fullName = personName.GetFullName();

        // Assert
        fullName.Should().Be(expectedFullName);
    }

    #endregion

    #region ToString

    [Fact]
    public void ToString_ShouldReturnFullName()
    {
        // Arrange
        var personName = PersonName.Create("John", "Doe").Value;

        // Act
        var result = personName.ToString();

        // Assert
        result.Should().Be("John Doe");
    }

    #endregion

    #region Value Object Equality

    [Fact]
    public void Equals_WithSameFirstAndLastName_ShouldReturnTrue()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("John", "Doe").Value;

        // Act & Assert
        personName1.Equals(personName2).Should().BeTrue();
        (personName1 == personName2).Should().BeTrue();
        (personName1 != personName2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentFirstName_ShouldReturnFalse()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("Jane", "Doe").Value;

        // Act & Assert
        personName1.Equals(personName2).Should().BeFalse();
        (personName1 == personName2).Should().BeFalse();
        (personName1 != personName2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentLastName_ShouldReturnFalse()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("John", "Smith").Value;

        // Act & Assert
        personName1.Equals(personName2).Should().BeFalse();
        (personName1 == personName2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentCasing_ShouldReturnFalse()
    {
        // Arrange - PersonName is case-sensitive
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("john", "doe").Value;

        // Act & Assert
        personName1.Equals(personName2).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ShouldReturnSameHashCode()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("John", "Doe").Value;

        // Act & Assert
        personName1.GetHashCode().Should().Be(personName2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentValues_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("Jane", "Smith").Value;

        // Act & Assert
        personName1.GetHashCode().Should().NotBe(personName2.GetHashCode());
    }

    #endregion

    #region Immutability

    [Fact]
    public void PersonName_ShouldBeImmutable()
    {
        // Arrange
        var personName = PersonName.Create("John", "Doe").Value;

        // Act - Attempting to get properties multiple times
        var firstName1 = personName.FirstName;
        var firstName2 = personName.FirstName;
        var lastName1 = personName.LastName;
        var lastName2 = personName.LastName;

        // Assert - Should always return the same values
        firstName1.Should().Be(firstName2);
        lastName1.Should().Be(lastName2);
        firstName1.Should().Be("John");
        lastName1.Should().Be("Doe");
    }

    #endregion

    #region Value Object Semantics

    [Fact]
    public void PersonName_ShouldHaveValueSemantics()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("John", "Doe").Value;

        // Assert - Different instances with same value should be equal
        personName1.Should().NotBeSameAs(personName2); // Different references
        personName1.Should().Be(personName2); // But equal values
    }

    [Fact]
    public void PersonName_InCollection_ShouldWorkCorrectlyWithHashSet()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("Jane", "Smith").Value;
        var personName3 = PersonName.Create("John", "Doe").Value; // Same as personName1

        var personNameSet = new HashSet<PersonName> { personName1, personName2 };

        // Act & Assert
        personNameSet.Should().Contain(personName1);
        personNameSet.Should().Contain(personName2);
        personNameSet.Should().Contain(personName3); // Should find it
        personNameSet.Count.Should().Be(2); // Should not add duplicate
    }

    [Fact]
    public void PersonName_InCollection_ShouldWorkCorrectlyAsDictionaryKey()
    {
        // Arrange
        var personName1 = PersonName.Create("John", "Doe").Value;
        var personName2 = PersonName.Create("John", "Doe").Value;

        var dictionary = new Dictionary<PersonName, string>
        {
            [personName1] = "Value1"
        };

        // Act & Assert
        dictionary.ContainsKey(personName2).Should().BeTrue();
        dictionary[personName2].Should().Be("Value1");
    }

    #endregion

    #region Boundary Testing

    [Fact]
    public void Create_WithSingleCharacterNames_ShouldSucceed()
    {
        // Arrange
        var firstName = "A";
        var lastName = "B";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithExactly50CharacterFirstName_ShouldSucceed()
    {
        // Arrange
        var firstName = new string('J', 50);
        var lastName = "Doe";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithExactly50CharacterLastName_ShouldSucceed()
    {
        // Arrange
        var firstName = "John";
        var lastName = new string('D', 50);

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.LastName.Length.Should().Be(50);
    }

    [Fact]
    public void Create_AfterTrimming_FirstNameBecomesEmpty_ShouldFail()
    {
        // Arrange - Only whitespace, becomes empty after trim
        var firstName = "     ";
        var lastName = "Doe";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.FirstNameEmpty());
    }

    [Fact]
    public void Create_AfterTrimming_LastNameBecomesEmpty_ShouldFail()
    {
        // Arrange
        var firstName = "John";
        var lastName = "     ";

        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.PersonName.LastNameEmpty());
    }

    #endregion

    #region Edge Cases

    [Theory]
    [InlineData("  John  ", "  Doe  ", "John", "Doe")]
    [InlineData("\tJohn\t", "\tDoe\t", "John", "Doe")]
    [InlineData("\nJohn\n", "\nDoe\n", "John", "Doe")]
    public void Create_WithVariousWhitespaceTypes_ShouldTrimCorrectly(
        string firstName, string lastName, string expectedFirstName, string expectedLastName)
    {
        // Act
        var result = PersonName.Create(firstName, lastName);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FirstName.Should().Be(expectedFirstName);
        result.Value.LastName.Should().Be(expectedLastName);
    }

    [Fact]
    public void GetFullName_WithLongNames_ShouldConcatenateCorrectly()
    {
        // Arrange
        var firstName = new string('J', 50);
        var lastName = new string('D', 50);
        var personName = PersonName.Create(firstName, lastName).Value;

        // Act
        var fullName = personName.GetFullName();

        // Assert
        fullName.Length.Should().Be(101); // 50 + 1 (space) + 50
        fullName.Should().StartWith(firstName);
        fullName.Should().EndWith(lastName);
        fullName.Should().Contain(" ");
    }

    #endregion
}
