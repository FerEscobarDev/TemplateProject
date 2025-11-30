using FluentValidation;

namespace TemplateProject.Application.Users.RefreshToken;

public class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator()
    {
        RuleFor(refreshTokenCommand => refreshTokenCommand.RefreshToken)
            .NotEmpty().WithMessage("Refresh token is required.");
    }
}
