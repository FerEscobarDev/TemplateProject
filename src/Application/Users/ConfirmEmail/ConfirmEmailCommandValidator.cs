using FluentValidation;

namespace TemplateProject.Application.Users.ConfirmEmail;

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(confirmEmailCommand => confirmEmailCommand.Token)
            .NotEmpty().WithMessage("Token is required.");
    }
}
