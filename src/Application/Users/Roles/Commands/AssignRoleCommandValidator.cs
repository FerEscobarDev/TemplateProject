using FluentValidation;

namespace TemplateProject.Application.Users.Roles.Commands;

public class AssignRoleCommandValidator : AbstractValidator<AssignRoleCommand>
{
    public AssignRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required.")
            .Length(2, 50)
            .WithMessage("Role name must be between 2 and 50 characters.")
            .Matches(@"^[a-zA-Z0-9_-]+$")
            .WithMessage("Role name can only contain letters, numbers, underscores, and hyphens.");

        RuleFor(x => x.RoleDescription)
            .NotEmpty()
            .WithMessage("Role description is required.")
            .MaximumLength(200)
            .WithMessage("Role description cannot exceed 200 characters.");

        RuleFor(x => x.AssignedBy)
            .NotEmpty()
            .WithMessage("Assigned by user ID is required.");
    }
}
