using System.Text.RegularExpressions;
using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class Email : ValueObject
{
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Result<Email> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<Email>(UserErrors.Email.Empty());

        value = value.Trim().ToLowerInvariant();

        if (value.Length > 256)
            return Result.Failure<Email>(UserErrors.Email.TooLong());

        if (!EmailRegex.IsMatch(value))
            return Result.Failure<Email>(UserErrors.Email.Invalid());

        return Result.Success(new Email(value));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(Email email) => email.Value;

    public override string ToString() => Value;
}
