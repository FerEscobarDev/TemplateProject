using FluentValidation;

namespace TemplateProject.Application.Users.Roles.Commands;

public class RevokeRoleCommandValidator : AbstractValidator<RevokeRoleCommand>
{
    public RevokeRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required.")
            .Length(2, 50)
            .WithMessage("Role name must be between 2 and 50 characters.");

        RuleFor(x => x.RevokedBy)
            .NotEmpty()
            .WithMessage("Revoked by user ID is required.");
    }
}
