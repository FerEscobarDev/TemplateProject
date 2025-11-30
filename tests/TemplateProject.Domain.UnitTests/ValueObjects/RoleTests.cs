using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.ValueObjects;

/// <summary>
/// Unit tests for the Role value object.
/// Tests validation rules, system role behavior, modification constraints, and value object equality semantics.
/// </summary>
public class RoleTests
{
    #region Create - Success Cases

    [Fact]
    public void Create_WithValidRoleData_ShouldReturnSuccess()
    {
        // Arrange
        var name = "Admin";
        var description = "Administrator role with full permissions";

        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Admin");
        result.Value.Description.Should().Be("Administrator role with full permissions");
        result.Value.IsSystemRole.Should().BeFalse();
    }

    [Theory]
    [InlineData("Admin", "Administrator role")]
    [InlineData("User", "Standard user role")]
    [InlineData("Moderator", "Content moderator")]
    [InlineData("AB", "Minimum length role")]
    [InlineData("SuperAdministrator", "Role with long name")]
    public void Create_WithVariousValidRoles_ShouldReturnSuccess(string name, string description)
    {
        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be(name);
        result.Value.Description.Should().Be(description);
    }

    [Fact]
    public void Create_WithMinimumNameLength_ShouldSucceed()
    {
        // Arrange - 2 characters (minimum)
        var name = "AB";
        var description = "Test role";

        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(2);
    }

    [Fact]
    public void Create_WithMaximumNameLength_ShouldSucceed()
    {
        // Arrange - 50 characters (maximum)
        var name = new string('A', 50);
        var description = "Test role";

        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithMaximumDescriptionLength_ShouldSucceed()
    {
        // Arrange - 200 characters (maximum)
        var name = "Admin";
        var description = new string('D', 200);

        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Length.Should().Be(200);
    }

    [Fact]
    public void Create_WithLeadingAndTrailingWhitespace_ShouldTrimAndSucceed()
    {
        // Arrange
        var name = "  Admin  ";
        var description = "  Administrator role  ";

        // Act
        var result = Role.Create(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Admin");
        result.Value.Description.Should().Be("Administrator role");
    }

    [Theory]
    [InlineData("admin-role")]
    [InlineData("user_role")]
    [InlineData("moderator123")]
    [InlineData("Super-Admin_2024")]
    [InlineData("role-name-with-hyphens")]
    [InlineData("role_name_with_underscores")]
    public void Create_WithAllowedSpecialCharacters_ShouldSucceed(string name)
    {
        // Act
        var result = Role.Create(name, "Test description");

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_AsNonSystemRole_ShouldHaveIsSystemRoleFalse()
    {
        // Arrange
        var name = "CustomRole";
        var description = "Custom role";

        // Act
        var result = Role.Create(name, description, isSystemRole: false);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsSystemRole.Should().BeFalse();
    }

    #endregion

    #region Create - System Role

    [Fact]
    public void Create_AsSystemRole_ShouldHaveIsSystemRoleTrue()
    {
        // Arrange
        var name = "Admin";
        var description = "System administrator";

        // Act
        var result = Role.Create(name, description, isSystemRole: true);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsSystemRole.Should().BeTrue();
    }

    [Fact]
    public void CreateSystemRole_ShouldCreateWithIsSystemRoleTrue()
    {
        // Arrange
        var name = "Admin";
        var description = "System administrator";

        // Act
        var result = Role.CreateSystemRole(name, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsSystemRole.Should().BeTrue();
        result.Value.Name.Should().Be("Admin");
        result.Value.Description.Should().Be("System administrator");
    }

    [Fact]
    public void CreateSystemRole_WithInvalidData_ShouldReturnFailure()
    {
        // Act
        var result = Role.CreateSystemRole("", "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    #endregion

    #region Create - Failure Cases - Name

    [Fact]
    public void Create_WithNullName_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create(null, "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameEmpty());
    }

    [Fact]
    public void Create_WithEmptyName_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create("", "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceName_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create("   ", "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameEmpty());
    }

    [Fact]
    public void Create_WithNameTooShort_ShouldReturnFailure()
    {
        // Arrange - 1 character (below minimum of 2)
        var name = "A";

        // Act
        var result = Role.Create(name, "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameTooShort());
    }

    [Fact]
    public void Create_WithNameTooLong_ShouldReturnFailure()
    {
        // Arrange - 51 characters (exceeds maximum of 50)
        var name = new string('A', 51);

        // Act
        var result = Role.Create(name, "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameTooLong());
    }

    [Theory]
    [InlineData("admin role")] // Space
    [InlineData("admin@role")] // @
    [InlineData("admin#role")] // #
    [InlineData("admin$role")] // $
    [InlineData("admin%role")] // %
    [InlineData("admin&role")] // &
    [InlineData("admin*role")] // *
    [InlineData("admin+role")] // +
    [InlineData("admin=role")] // =
    [InlineData("admin!role")] // !
    [InlineData("admin?role")] // ?
    [InlineData("admin/role")] // /
    [InlineData("admin\\role")] // \
    [InlineData("admin|role")] // |
    [InlineData("admin.role")] // . (not allowed)
    public void Create_WithInvalidCharactersInName_ShouldReturnFailure(string invalidName)
    {
        // Act
        var result = Role.Create(invalidName, "Description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.NameInvalid());
    }

    #endregion

    #region Create - Failure Cases - Description

    [Fact]
    public void Create_WithNullDescription_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create("Admin", null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithEmptyDescription_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create("Admin", "");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceDescription_ShouldReturnFailure()
    {
        // Act
        var result = Role.Create("Admin", "   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithDescriptionTooLong_ShouldReturnFailure()
    {
        // Arrange - 201 characters (exceeds maximum of 200)
        var description = new string('D', 201);

        // Act
        var result = Role.Create("Admin", description);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Role.DescriptionTooLong());
    }

    #endregion

    #region Business Rules - CanBeDeleted

    [Fact]
    public void CanBeDeleted_WhenSystemRole_ShouldReturnFalse()
    {
        // Arrange
        var systemRole = Role.CreateSystemRole("Admin", "System administrator").Value;

        // Act
        var canBeDeleted = systemRole.CanBeDeleted();

        // Assert
        canBeDeleted.Should().BeFalse();
    }

    [Fact]
    public void CanBeDeleted_WhenNonSystemRole_ShouldReturnTrue()
    {
        // Arrange
        var customRole = Role.Create("CustomRole", "Custom role", isSystemRole: false).Value;

        // Act
        var canBeDeleted = customRole.CanBeDeleted();

        // Assert
        canBeDeleted.Should().BeTrue();
    }

    #endregion

    #region Business Rules - CanBeModified

    [Fact]
    public void CanBeModified_WhenSystemRole_ShouldReturnFalse()
    {
        // Arrange
        var systemRole = Role.CreateSystemRole("Admin", "System administrator").Value;

        // Act
        var canBeModified = systemRole.CanBeModified();

        // Assert
        canBeModified.Should().BeFalse();
    }

    [Fact]
    public void CanBeModified_WhenNonSystemRole_ShouldReturnTrue()
    {
        // Arrange
        var customRole = Role.Create("CustomRole", "Custom role", isSystemRole: false).Value;

        // Act
        var canBeModified = customRole.CanBeModified();

        // Assert
        canBeModified.Should().BeTrue();
    }

    #endregion

    #region Value Object Equality

    [Fact]
    public void Equals_WithSameNameAndDescription_ShouldReturnTrue()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Administrator", false).Value;
        var role2 = Role.Create("Admin", "Administrator", false).Value;

        // Act & Assert
        role1.Equals(role2).Should().BeTrue();
        (role1 == role2).Should().BeTrue();
        (role1 != role2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentName_ShouldReturnFalse()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Description", false).Value;
        var role2 = Role.Create("User", "Description", false).Value;

        // Act & Assert
        role1.Equals(role2).Should().BeFalse();
        (role1 == role2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentDescription_ShouldReturnFalse()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Description1", false).Value;
        var role2 = Role.Create("Admin", "Description2", false).Value;

        // Act & Assert
        role1.Equals(role2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentIsSystemRole_ShouldReturnFalse()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Description", isSystemRole: true).Value;
        var role2 = Role.Create("Admin", "Description", isSystemRole: false).Value;

        // Act & Assert
        role1.Equals(role2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentCasing_ShouldReturnTrue()
    {
        // Note: Equality uses ToUpperInvariant for name comparison
        // Arrange
        var role1 = Role.Create("Admin", "Description", false).Value;
        var role2 = Role.Create("ADMIN", "Description", false).Value;

        // Act & Assert
        role1.Equals(role2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ShouldReturnSameHashCode()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Description", false).Value;
        var role2 = Role.Create("Admin", "Description", false).Value;

        // Act & Assert
        role1.GetHashCode().Should().Be(role2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentCasing_ShouldReturnSameHashCode()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Description", false).Value;
        var role2 = Role.Create("ADMIN", "Description", false).Value;

        // Act & Assert
        role1.GetHashCode().Should().Be(role2.GetHashCode());
    }

    #endregion

    #region Implicit Conversion and ToString

    [Fact]
    public void ImplicitConversion_ToString_ShouldReturnName()
    {
        // Arrange
        var role = Role.Create("Admin", "Administrator").Value;

        // Act
        string roleName = role;

        // Assert
        roleName.Should().Be("Admin");
    }

    [Fact]
    public void ToString_ShouldReturnRoleName()
    {
        // Arrange
        var role = Role.Create("Admin", "Administrator").Value;

        // Act
        var result = role.ToString();

        // Assert
        result.Should().Be("Admin");
    }

    #endregion

    #region Immutability

    [Fact]
    public void Role_ShouldBeImmutable()
    {
        // Arrange
        var role = Role.Create("Admin", "Administrator", true).Value;

        // Act - Attempting to get properties multiple times
        var name1 = role.Name;
        var name2 = role.Name;
        var description1 = role.Description;
        var description2 = role.Description;
        var isSystemRole1 = role.IsSystemRole;
        var isSystemRole2 = role.IsSystemRole;

        // Assert - Should always return the same values
        name1.Should().Be(name2).And.Be("Admin");
        description1.Should().Be(description2).And.Be("Administrator");
        isSystemRole1.Should().Be(isSystemRole2).And.BeTrue();
    }

    #endregion

    #region Value Object Semantics

    [Fact]
    public void Role_ShouldHaveValueSemantics()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Administrator", false).Value;
        var role2 = Role.Create("Admin", "Administrator", false).Value;

        // Assert - Different instances with same value should be equal
        role1.Should().NotBeSameAs(role2); // Different references
        role1.Should().Be(role2); // But equal values
    }

    [Fact]
    public void Role_InCollection_ShouldWorkCorrectlyWithHashSet()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Administrator", false).Value;
        var role2 = Role.Create("User", "Standard user", false).Value;
        var role3 = Role.Create("ADMIN", "Administrator", false).Value; // Same as role1

        var roleSet = new HashSet<Role> { role1, role2 };

        // Act & Assert
        roleSet.Should().Contain(role1);
        roleSet.Should().Contain(role2);
        roleSet.Should().Contain(role3); // Should find it (case-insensitive)
        roleSet.Count.Should().Be(2); // Should not add duplicate
    }

    [Fact]
    public void Role_InCollection_ShouldWorkCorrectlyAsDictionaryKey()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Administrator", false).Value;
        var role2 = Role.Create("ADMIN", "Administrator", false).Value;

        var dictionary = new Dictionary<Role, string>
        {
            [role1] = "Value1"
        };

        // Act & Assert
        dictionary.ContainsKey(role2).Should().BeTrue();
        dictionary[role2].Should().Be("Value1");
    }

    #endregion

    #region Boundary Testing

    [Fact]
    public void Create_WithExactly2CharacterName_ShouldSucceed()
    {
        // Arrange
        var name = "AB";

        // Act
        var result = Role.Create(name, "Description");

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithExactly50CharacterName_ShouldSucceed()
    {
        // Arrange
        var name = new string('A', 50);

        // Act
        var result = Role.Create(name, "Description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithExactly200CharacterDescription_ShouldSucceed()
    {
        // Arrange
        var description = new string('D', 200);

        // Act
        var result = Role.Create("Admin", description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Length.Should().Be(200);
    }

    #endregion

    #region Case Sensitivity

    [Fact]
    public void Create_NamePreservesOriginalCase()
    {
        // Arrange
        var name = "CustomRole";

        // Act
        var result = Role.Create(name, "Description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("CustomRole");
    }

    [Fact]
    public void Equals_NamesComparedCaseInsensitive()
    {
        // Arrange
        var role1 = Role.Create("Admin", "Desc", false).Value;
        var role2 = Role.Create("admin", "Desc", false).Value;
        var role3 = Role.Create("ADMIN", "Desc", false).Value;

        // Act & Assert
        role1.Should().Be(role2);
        role1.Should().Be(role3);
        role2.Should().Be(role3);
    }

    #endregion
}
