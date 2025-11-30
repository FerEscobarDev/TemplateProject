using FluentValidation;

namespace TemplateProject.Application.Users.Roles.Commands;

public class GrantPermissionCommandValidator : AbstractValidator<GrantPermissionCommand>
{
    public GrantPermissionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(x => x.PermissionName)
            .NotEmpty()
            .WithMessage("Permission name is required.")
            .Length(3, 100)
            .WithMessage("Permission name must be between 3 and 100 characters.")
            .Matches(@"^[a-zA-Z0-9_.-]+$")
            .WithMessage("Permission name can only contain letters, numbers, underscores, dots, and hyphens.");

        RuleFor(x => x.PermissionCategory)
            .NotEmpty()
            .WithMessage("Permission category is required.")
            .MaximumLength(50)
            .WithMessage("Permission category cannot exceed 50 characters.");

        RuleFor(x => x.PermissionDescription)
            .NotEmpty()
            .WithMessage("Permission description is required.")
            .MaximumLength(300)
            .WithMessage("Permission description cannot exceed 300 characters.");

        RuleFor(x => x.GrantedBy)
            .NotEmpty()
            .WithMessage("Granted by user ID is required.");
    }
}
