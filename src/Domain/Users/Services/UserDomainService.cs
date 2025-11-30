using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

public class UserDomainService
{
    private readonly IUserUniquenessChecker _uniquenessChecker;

    public UserDomainService(IUserUniquenessChecker uniquenessChecker)
    {
        _uniquenessChecker = uniquenessChecker;
    }

    public async Task<Result<User>> CreateUserAsync(
        string firstName,
        string lastName,
        string userName,
        string email,
        string passwordHash,
        CancellationToken cancellationToken = default)
    {
        // Verificar unicidad del email
        if (!await _uniquenessChecker.IsEmailUniqueAsync(email, cancellationToken))
        {
            return Result.Failure<User>(Error.Conflict(
                "Users.EmailNotUnique",
                "A user with this email already exists."));
        }

        // Verificar unicidad del username
        if (!await _uniquenessChecker.IsUserNameUniqueAsync(userName, cancellationToken))
        {
            return Result.Failure<User>(Error.Conflict(
                "Users.UserNameNotUnique",
                "A user with this username already exists."));
        }

        // Crear el usuario usando el factory method
        var userResult = User.Create(firstName, lastName, userName, email, passwordHash);

        return userResult;
    }

    public async Task<Result> CanUpdateEmailAsync(
        User user,
        string newEmail,
        CancellationToken cancellationToken = default)
    {
        if (user.Email.Value.Equals(newEmail, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(Error.Problem(
                "Users.SameEmail",
                "The new email is the same as the current email."));
        }

        if (!await _uniquenessChecker.IsEmailUniqueAsync(newEmail, user.Id, cancellationToken))
        {
            return Result.Failure(Error.Conflict(
                "Users.EmailNotUnique",
                "A user with this email already exists."));
        }

        return Result.Success();
    }

    public async Task<Result> CanUpdateUserNameAsync(
        User user,
        string newUserName,
        CancellationToken cancellationToken = default)
    {
        if (user.UserName.Value.Equals(newUserName, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(Error.Problem(
                "Users.SameUserName",
                "The new username is the same as the current username."));
        }

        if (!await _uniquenessChecker.IsUserNameUniqueAsync(newUserName, user.Id, cancellationToken))
        {
            return Result.Failure(Error.Conflict(
                "Users.UserNameNotUnique",
                "A user with this username already exists."));
        }

        return Result.Success();
    }
}
