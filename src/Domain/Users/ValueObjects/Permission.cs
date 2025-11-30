using System.Text.RegularExpressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class Permission : ValueObject
{
    private static readonly Regex PermissionNameRegex = new(
        @"^[a-zA-Z0-9_.-]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Name { get; }
    public string Category { get; }
    public string Description { get; }

    private Permission(string name, string category, string description)
    {
        Name = name;
        Category = category;
        Description = description;
    }

    public static Result<Permission> Create(string? name, string? category, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Permission>(UserErrors.Permission.NameEmpty());

        name = name.Trim();

        if (name.Length < 3)
            return Result.Failure<Permission>(UserErrors.Permission.NameTooShort());

        if (name.Length > 100)
            return Result.Failure<Permission>(UserErrors.Permission.NameTooLong());

        if (!PermissionNameRegex.IsMatch(name))
            return Result.Failure<Permission>(UserErrors.Permission.NameInvalid());

        if (string.IsNullOrWhiteSpace(category))
            return Result.Failure<Permission>(UserErrors.Permission.CategoryEmpty());

        category = category.Trim();

        if (category.Length > 50)
            return Result.Failure<Permission>(UserErrors.Permission.CategoryTooLong());

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<Permission>(UserErrors.Permission.DescriptionEmpty());

        description = description.Trim();

        if (description.Length > 300)
            return Result.Failure<Permission>(UserErrors.Permission.DescriptionTooLong());

        return Result.Success(new Permission(name, category, description));
    }

    public string GetFullName() => $"{Category}.{Name}";

    public bool BelongsToCategory(string categoryName) =>
        string.Equals(Category, categoryName, StringComparison.OrdinalIgnoreCase);

    public bool IsChildOf(Permission parent) =>
        Name.StartsWith($"{parent.Name}.", StringComparison.OrdinalIgnoreCase);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name.ToUpperInvariant();
        yield return Category.ToUpperInvariant();
        yield return Description;
    }

    public static implicit operator string(Permission permission) => permission.GetFullName();

    public override string ToString() => GetFullName();
}
