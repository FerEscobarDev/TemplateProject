using System.Text.RegularExpressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class UserName : ValueObject
{
    private static readonly Regex UserNameRegex = new(
        @"^[a-zA-Z0-9_.-]{3,30}$",
        RegexOptions.Compiled);

    public string Value { get; }

    private UserName(string value)
    {
        Value = value;
    }

    public static Result<UserName> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<UserName>(UserErrors.UserName.Empty());

        value = value.Trim();

        if (value.Length < 3)
            return Result.Failure<UserName>(UserErrors.UserName.TooShort());

        if (value.Length > 30)
            return Result.Failure<UserName>(UserErrors.UserName.TooLong());

        if (!UserNameRegex.IsMatch(value))
            return Result.Failure<UserName>(UserErrors.UserName.Invalid());

        return Result.Success(new UserName(value));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(UserName userName) => userName.Value;

    public override string ToString() => Value;
}
