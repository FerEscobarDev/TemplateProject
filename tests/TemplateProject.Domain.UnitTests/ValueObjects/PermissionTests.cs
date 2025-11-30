using FluentAssertions;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Domain.UnitTests.ValueObjects;

/// <summary>
/// Unit tests for the Permission value object.
/// Tests validation rules, hierarchical permission structure, category filtering, and value object equality semantics.
/// </summary>
public class PermissionTests
{
    #region Create - Success Cases

    [Fact]
    public void Create_WithValidPermissionData_ShouldReturnSuccess()
    {
        // Arrange
        var name = "create";
        var category = "users";
        var description = "Permission to create users";

        // Act
        var result = Permission.Create(name, category, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("create");
        result.Value.Category.Should().Be("users");
        result.Value.Description.Should().Be("Permission to create users");
    }

    [Theory]
    [InlineData("read", "users", "Read user data")]
    [InlineData("write", "posts", "Write posts")]
    [InlineData("delete", "comments", "Delete comments")]
    [InlineData("manage", "settings", "Manage system settings")]
    public void Create_WithVariousValidPermissions_ShouldReturnSuccess(
        string name, string category, string description)
    {
        // Act
        var result = Permission.Create(name, category, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be(name);
        result.Value.Category.Should().Be(category);
        result.Value.Description.Should().Be(description);
    }

    [Fact]
    public void Create_WithMinimumNameLength_ShouldSucceed()
    {
        // Arrange - 3 characters (minimum)
        var name = "abc";

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(3);
    }

    [Fact]
    public void Create_WithMaximumNameLength_ShouldSucceed()
    {
        // Arrange - 100 characters (maximum)
        var name = new string('a', 100);

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(100);
    }

    [Fact]
    public void Create_WithMaximumCategoryLength_ShouldSucceed()
    {
        // Arrange - 50 characters (maximum)
        var category = new string('c', 50);

        // Act
        var result = Permission.Create("name", category, "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Category.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithMaximumDescriptionLength_ShouldSucceed()
    {
        // Arrange - 300 characters (maximum)
        var description = new string('d', 300);

        // Act
        var result = Permission.Create("name", "category", description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Length.Should().Be(300);
    }

    [Fact]
    public void Create_WithLeadingAndTrailingWhitespace_ShouldTrimAndSucceed()
    {
        // Arrange
        var name = "  read  ";
        var category = "  users  ";
        var description = "  Read user data  ";

        // Act
        var result = Permission.Create(name, category, description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("read");
        result.Value.Category.Should().Be("users");
        result.Value.Description.Should().Be("Read user data");
    }

    [Theory]
    [InlineData("user.create")]
    [InlineData("user-create")]
    [InlineData("user_create")]
    [InlineData("user.create-posts")]
    [InlineData("admin.user.manage")]
    public void Create_WithAllowedSpecialCharacters_ShouldSucceed(string name)
    {
        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithHierarchicalPermissionName_ShouldSucceed()
    {
        // Arrange - Hierarchical permission using dots
        var name = "users.posts.comments.delete";

        // Act
        var result = Permission.Create(name, "content", "Delete comments on user posts");

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    #endregion

    #region Create - Failure Cases - Name

    [Fact]
    public void Create_WithNullName_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create(null, "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameEmpty());
    }

    [Fact]
    public void Create_WithEmptyName_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("", "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceName_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("   ", "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameEmpty());
    }

    [Fact]
    public void Create_WithNameTooShort_ShouldReturnFailure()
    {
        // Arrange - 2 characters (below minimum of 3)
        var name = "ab";

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameTooShort());
    }

    [Fact]
    public void Create_WithNameTooLong_ShouldReturnFailure()
    {
        // Arrange - 101 characters (exceeds maximum of 100)
        var name = new string('a', 101);

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameTooLong());
    }

    [Theory]
    [InlineData("permission name")] // Space
    [InlineData("permission@name")] // @
    [InlineData("permission#name")] // #
    [InlineData("permission$name")] // $
    [InlineData("permission%name")] // %
    [InlineData("permission&name")] // &
    [InlineData("permission*name")] // *
    [InlineData("permission+name")] // +
    [InlineData("permission=name")] // =
    [InlineData("permission!name")] // !
    [InlineData("permission?name")] // ?
    [InlineData("permission/name")] // /
    [InlineData("permission\\name")] // \
    [InlineData("permission|name")] // |
    public void Create_WithInvalidCharactersInName_ShouldReturnFailure(string invalidName)
    {
        // Act
        var result = Permission.Create(invalidName, "category", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.NameInvalid());
    }

    #endregion

    #region Create - Failure Cases - Category

    [Fact]
    public void Create_WithNullCategory_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", null, "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.CategoryEmpty());
    }

    [Fact]
    public void Create_WithEmptyCategory_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", "", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.CategoryEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceCategory_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", "   ", "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.CategoryEmpty());
    }

    [Fact]
    public void Create_WithCategoryTooLong_ShouldReturnFailure()
    {
        // Arrange - 51 characters (exceeds maximum of 50)
        var category = new string('c', 51);

        // Act
        var result = Permission.Create("name", category, "description");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.CategoryTooLong());
    }

    #endregion

    #region Create - Failure Cases - Description

    [Fact]
    public void Create_WithNullDescription_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", "category", null);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithEmptyDescription_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", "category", "");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithWhitespaceDescription_ShouldReturnFailure()
    {
        // Act
        var result = Permission.Create("name", "category", "   ");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.DescriptionEmpty());
    }

    [Fact]
    public void Create_WithDescriptionTooLong_ShouldReturnFailure()
    {
        // Arrange - 301 characters (exceeds maximum of 300)
        var description = new string('d', 301);

        // Act
        var result = Permission.Create("name", "category", description);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(UserErrors.Permission.DescriptionTooLong());
    }

    #endregion

    #region GetFullName

    [Fact]
    public void GetFullName_ShouldReturnCategoryDotName()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act
        var fullName = permission.GetFullName();

        // Assert
        fullName.Should().Be("users.create");
    }

    [Theory]
    [InlineData("read", "posts", "posts.read")]
    [InlineData("delete", "comments", "comments.delete")]
    [InlineData("manage", "settings", "settings.manage")]
    public void GetFullName_WithVariousPermissions_ShouldReturnCorrectFormat(
        string name, string category, string expectedFullName)
    {
        // Arrange
        var permission = Permission.Create(name, category, "Description").Value;

        // Act
        var fullName = permission.GetFullName();

        // Assert
        fullName.Should().Be(expectedFullName);
    }

    #endregion

    #region BelongsToCategory

    [Fact]
    public void BelongsToCategory_WithMatchingCategory_ShouldReturnTrue()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act
        var belongsToCategory = permission.BelongsToCategory("users");

        // Assert
        belongsToCategory.Should().BeTrue();
    }

    [Fact]
    public void BelongsToCategory_WithNonMatchingCategory_ShouldReturnFalse()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act
        var belongsToCategory = permission.BelongsToCategory("posts");

        // Assert
        belongsToCategory.Should().BeFalse();
    }

    [Fact]
    public void BelongsToCategory_IsCaseInsensitive()
    {
        // Arrange
        var permission = Permission.Create("create", "Users", "Create users").Value;

        // Act & Assert
        permission.BelongsToCategory("users").Should().BeTrue();
        permission.BelongsToCategory("USERS").Should().BeTrue();
        permission.BelongsToCategory("UsErS").Should().BeTrue();
    }

    #endregion

    #region IsChildOf

    [Fact]
    public void IsChildOf_WhenNameStartsWithParentName_ShouldReturnTrue()
    {
        // Arrange
        var parentPermission = Permission.Create("users", "admin", "User management").Value;
        var childPermission = Permission.Create("users.create", "admin", "Create users").Value;

        // Act
        var isChild = childPermission.IsChildOf(parentPermission);

        // Assert
        isChild.Should().BeTrue();
    }

    [Fact]
    public void IsChildOf_WhenNotAChild_ShouldReturnFalse()
    {
        // Arrange
        var permission1 = Permission.Create("users", "admin", "User management").Value;
        var permission2 = Permission.Create("posts", "content", "Post management").Value;

        // Act
        var isChild = permission2.IsChildOf(permission1);

        // Assert
        isChild.Should().BeFalse();
    }

    [Fact]
    public void IsChildOf_WithMultiLevelHierarchy_ShouldReturnTrue()
    {
        // Arrange
        var parentPermission = Permission.Create("users", "admin", "User management").Value;
        var childPermission = Permission.Create("users.posts.comments", "admin", "Comment management").Value;

        // Act
        var isChild = childPermission.IsChildOf(parentPermission);

        // Assert
        isChild.Should().BeTrue();
    }

    [Fact]
    public void IsChildOf_IsCaseInsensitive()
    {
        // Arrange
        var parentPermission = Permission.Create("Users", "admin", "User management").Value;
        var childPermission = Permission.Create("users.create", "admin", "Create users").Value;

        // Act
        var isChild = childPermission.IsChildOf(parentPermission);

        // Assert
        isChild.Should().BeTrue();
    }

    [Fact]
    public void IsChildOf_WhenNamesAreSimilarButNotHierarchical_ShouldReturnFalse()
    {
        // Arrange - "user" vs "users" should not match
        var permission1 = Permission.Create("user", "admin", "Single user").Value;
        var permission2 = Permission.Create("users", "admin", "Multiple users").Value;

        // Act
        var isChild = permission2.IsChildOf(permission1);

        // Assert
        isChild.Should().BeFalse();
    }

    #endregion

    #region Value Object Equality

    [Fact]
    public void Equals_WithSameNameCategoryAndDescription_ShouldReturnTrue()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Create users").Value;
        var permission2 = Permission.Create("create", "users", "Create users").Value;

        // Act & Assert
        permission1.Equals(permission2).Should().BeTrue();
        (permission1 == permission2).Should().BeTrue();
        (permission1 != permission2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentName_ShouldReturnFalse()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("delete", "users", "Description").Value;

        // Act & Assert
        permission1.Equals(permission2).Should().BeFalse();
        (permission1 == permission2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentCategory_ShouldReturnFalse()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("create", "posts", "Description").Value;

        // Act & Assert
        permission1.Equals(permission2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentDescription_ShouldReturnFalse()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description1").Value;
        var permission2 = Permission.Create("create", "users", "Description2").Value;

        // Act & Assert
        permission1.Equals(permission2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentCasing_ShouldReturnTrue()
    {
        // Note: Equality uses ToUpperInvariant for name and category comparison
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("CREATE", "USERS", "Description").Value;

        // Act & Assert
        permission1.Equals(permission2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameValues_ShouldReturnSameHashCode()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("create", "users", "Description").Value;

        // Act & Assert
        permission1.GetHashCode().Should().Be(permission2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentCasing_ShouldReturnSameHashCode()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("CREATE", "USERS", "Description").Value;

        // Act & Assert
        permission1.GetHashCode().Should().Be(permission2.GetHashCode());
    }

    #endregion

    #region Implicit Conversion and ToString

    [Fact]
    public void ImplicitConversion_ToString_ShouldReturnFullName()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act
        string permissionString = permission;

        // Assert
        permissionString.Should().Be("users.create");
    }

    [Fact]
    public void ToString_ShouldReturnFullName()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act
        var result = permission.ToString();

        // Assert
        result.Should().Be("users.create");
    }

    #endregion

    #region Immutability

    [Fact]
    public void Permission_ShouldBeImmutable()
    {
        // Arrange
        var permission = Permission.Create("create", "users", "Create users").Value;

        // Act - Attempting to get properties multiple times
        var name1 = permission.Name;
        var name2 = permission.Name;
        var category1 = permission.Category;
        var category2 = permission.Category;
        var description1 = permission.Description;
        var description2 = permission.Description;

        // Assert - Should always return the same values
        name1.Should().Be(name2).And.Be("create");
        category1.Should().Be(category2).And.Be("users");
        description1.Should().Be(description2).And.Be("Create users");
    }

    #endregion

    #region Value Object Semantics

    [Fact]
    public void Permission_ShouldHaveValueSemantics()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("create", "users", "Description").Value;

        // Assert - Different instances with same value should be equal
        permission1.Should().NotBeSameAs(permission2); // Different references
        permission1.Should().Be(permission2); // But equal values
    }

    [Fact]
    public void Permission_InCollection_ShouldWorkCorrectlyWithHashSet()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("delete", "users", "Description").Value;
        var permission3 = Permission.Create("CREATE", "USERS", "Description").Value; // Same as permission1

        var permissionSet = new HashSet<Permission> { permission1, permission2 };

        // Act & Assert
        permissionSet.Should().Contain(permission1);
        permissionSet.Should().Contain(permission2);
        permissionSet.Should().Contain(permission3); // Should find it
        permissionSet.Count.Should().Be(2); // Should not add duplicate
    }

    [Fact]
    public void Permission_InCollection_ShouldWorkCorrectlyAsDictionaryKey()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Description").Value;
        var permission2 = Permission.Create("CREATE", "USERS", "Description").Value;

        var dictionary = new Dictionary<Permission, string>
        {
            [permission1] = "Value1"
        };

        // Act & Assert
        dictionary.ContainsKey(permission2).Should().BeTrue();
        dictionary[permission2].Should().Be("Value1");
    }

    #endregion

    #region Boundary Testing

    [Fact]
    public void Create_WithExactly3CharacterName_ShouldSucceed()
    {
        // Arrange
        var name = "abc";

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Create_WithExactly100CharacterName_ShouldSucceed()
    {
        // Arrange
        var name = new string('a', 100);

        // Act
        var result = Permission.Create(name, "category", "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Length.Should().Be(100);
    }

    [Fact]
    public void Create_WithExactly50CharacterCategory_ShouldSucceed()
    {
        // Arrange
        var category = new string('c', 50);

        // Act
        var result = Permission.Create("name", category, "description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Category.Length.Should().Be(50);
    }

    [Fact]
    public void Create_WithExactly300CharacterDescription_ShouldSucceed()
    {
        // Arrange
        var description = new string('d', 300);

        // Act
        var result = Permission.Create("name", "category", description);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Length.Should().Be(300);
    }

    #endregion

    #region Hierarchical Permission Testing

    [Theory]
    [InlineData("users.create", "users", true)]
    [InlineData("users.posts.delete", "users", true)]
    [InlineData("users.posts.comments.moderate", "users.posts", true)]
    [InlineData("admin.system.config", "admin", true)]
    [InlineData("posts", "users", false)]
    public void IsChildOf_WithVariousHierarchies_ShouldWorkCorrectly(
        string childName, string parentName, bool expectedResult)
    {
        // Arrange
        var parent = Permission.Create(parentName, "category", "Parent").Value;
        var child = Permission.Create(childName, "category", "Child").Value;

        // Act
        var isChild = child.IsChildOf(parent);

        // Assert
        isChild.Should().Be(expectedResult);
    }

    [Fact]
    public void GetFullName_WithHierarchicalPermissionName_ShouldIncludeCategory()
    {
        // Arrange
        var permission = Permission.Create("posts.comments.delete", "content", "Delete comments").Value;

        // Act
        var fullName = permission.GetFullName();

        // Assert
        fullName.Should().Be("content.posts.comments.delete");
    }

    #endregion

    #region Case Sensitivity

    [Fact]
    public void Create_PreservesOriginalCase()
    {
        // Arrange
        var name = "CreateUser";
        var category = "UserManagement";

        // Act
        var result = Permission.Create(name, category, "Description");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("CreateUser");
        result.Value.Category.Should().Be("UserManagement");
    }

    [Fact]
    public void Equals_NameAndCategoryComparedCaseInsensitive()
    {
        // Arrange
        var permission1 = Permission.Create("create", "users", "Desc").Value;
        var permission2 = Permission.Create("CREATE", "USERS", "Desc").Value;
        var permission3 = Permission.Create("Create", "Users", "Desc").Value;

        // Act & Assert
        permission1.Should().Be(permission2);
        permission1.Should().Be(permission3);
        permission2.Should().Be(permission3);
    }

    #endregion
}
