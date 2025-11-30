using FluentValidation;

namespace TemplateProject.Application.Users.ForgotPassword;

public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator()
    {
        // SECURITY: Only validate that email is not empty
        // Do NOT validate email format or user existence to prevent information disclosure
        // The handler implements proper security by always returning success regardless of email validity
        RuleFor(forgotPasswordCommand => forgotPasswordCommand.Email)
            .NotEmpty().WithMessage("Email is required.");
    }
}
