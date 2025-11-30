using FluentValidation;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Users.GetConfirmableUser;

namespace TemplateProject.Application.Users.Register;

internal sealed class RegisterUserValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserValidator(IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse> queryHandler)
    {
        RuleFor(registerUserCommand => registerUserCommand.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .Length(3, 250).WithMessage("First must be between 3 and 250 characters.")
            .Matches(@"^[A-Za-zÁÉÍÓÚáéíóúñÑ\s]+$").WithMessage("First name can only contain letters.");

        RuleFor(registerUserCommand => registerUserCommand.LastName)
            .NotEmpty().WithMessage("LastName name is required.")
            .Length(3, 250).WithMessage("LastName must be between 3 and 250 characters.")
            .Matches(@"^[A-Za-zÁÉÍÓÚáéíóúñÑ\s]+$").WithMessage("LastName name can only contain letters.");

        RuleFor(registerUserCommand => registerUserCommand.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(registerUserCommand => registerUserCommand.Email)
            .MustAsync(async (email, cancellationToken) =>
            {
                var response = await queryHandler.Handle(new ConfirmableUserQuery(email), cancellationToken);
                return response != null && response.IsSuccess && !response.Value.Exist;
            })
            .WithMessage("Invalid email address.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(registerUserCommand => registerUserCommand.UserName)
            .NotEmpty().WithMessage("Username is required.")
            .Length(3, 20).WithMessage("Username must be between 3 and 20 characters.")
            .Matches(@"^[a-zA-Z0-9_-]+$").WithMessage("Username can only contain letters, numbers, underscores, and hyphens.");

        RuleFor(registerUserCommand => registerUserCommand.UserName)
            .Must(username => !char.IsDigit(username.First()))
            .WithMessage("Username cannot start with a number.")
            .When(x => !string.IsNullOrWhiteSpace(x.UserName) && x.UserName.Length > 0);

        RuleFor(registerUserCommand => registerUserCommand.UserName)
            .Must(username => !username.StartsWith("-") && !username.StartsWith("_"))
            .WithMessage("Username cannot start with a symbol.")
            .When(x => !string.IsNullOrWhiteSpace(x.UserName) && x.UserName.Length > 0);

        RuleFor(registerUserCommand => registerUserCommand.UserName)
            .MustAsync(async (userName, cancellationToken) =>
            {
                var response = await queryHandler.Handle(new ConfirmableUserQuery(userName), cancellationToken);
                return response != null && response.IsSuccess && !response.Value.Exist;
            })
            .WithMessage("Username is not available.")
            .When(x => !string.IsNullOrWhiteSpace(x.UserName));

        RuleFor(registerUserCommand => registerUserCommand.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one number.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");

        RuleFor(registerUserCommand => registerUserCommand.ConfirmPassword)
            .Equal(registerUserCommand => registerUserCommand.Password)
            .WithMessage("Passwords do not match.");

    }
}
