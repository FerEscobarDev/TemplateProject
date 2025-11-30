using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.ValueObjects;

public sealed class PersonName : ValueObject
{
    public string FirstName { get; }
    public string LastName { get; }

    private PersonName(string firstName, string lastName)
    {
        FirstName = firstName;
        LastName = lastName;
    }

    public static Result<PersonName> Create(string? firstName, string? lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            return Result.Failure<PersonName>(UserErrors.PersonName.FirstNameEmpty());

        if (string.IsNullOrWhiteSpace(lastName))
            return Result.Failure<PersonName>(UserErrors.PersonName.LastNameEmpty());

        firstName = firstName.Trim();
        lastName = lastName.Trim();

        if (firstName.Length > 50)
            return Result.Failure<PersonName>(UserErrors.PersonName.FirstNameTooLong());

        if (lastName.Length > 50)
            return Result.Failure<PersonName>(UserErrors.PersonName.LastNameTooLong());

        return Result.Success(new PersonName(firstName, lastName));
    }

    public string GetFullName() => $"{FirstName} {LastName}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FirstName;
        yield return LastName;
    }

    public override string ToString() => GetFullName();
}
