using System.Text.RegularExpressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class Role : ValueObject
{
    private static readonly Regex RoleNameRegex = new(
        @"^[a-zA-Z0-9_-]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Name { get; }
    public string Description { get; }
    public bool IsSystemRole { get; }

    private Role(string name, string description, bool isSystemRole)
    {
        Name = name;
        Description = description;
        IsSystemRole = isSystemRole;
    }

    public static Result<Role> Create(string? name, string? description, bool isSystemRole = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<Role>(UserErrors.Role.NameEmpty());

        name = name.Trim();

        if (name.Length < 2)
            return Result.Failure<Role>(UserErrors.Role.NameTooShort());

        if (name.Length > 50)
            return Result.Failure<Role>(UserErrors.Role.NameTooLong());

        if (!RoleNameRegex.IsMatch(name))
            return Result.Failure<Role>(UserErrors.Role.NameInvalid());

        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<Role>(UserErrors.Role.DescriptionEmpty());

        description = description.Trim();

        if (description.Length > 200)
            return Result.Failure<Role>(UserErrors.Role.DescriptionTooLong());

        return Result.Success(new Role(name, description, isSystemRole));
    }

    public static Result<Role> CreateSystemRole(string name, string description)
    {
        return Create(name, description, isSystemRole: true);
    }

    public bool CanBeDeleted() => !IsSystemRole;

    public bool CanBeModified() => !IsSystemRole;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Name.ToUpperInvariant();
        yield return Description;
        yield return IsSystemRole;
    }

    public static implicit operator string(Role role) => role.Name;

    public override string ToString() => Name;
}
