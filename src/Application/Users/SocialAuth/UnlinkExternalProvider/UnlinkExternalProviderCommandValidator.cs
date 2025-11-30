using FluentValidation;

namespace TemplateProject.Application.Users.SocialAuth.UnlinkExternalProvider;

/// <summary>
/// Validator for UnlinkExternalProviderCommand.
/// </summary>
internal sealed class UnlinkExternalProviderCommandValidator : AbstractValidator<UnlinkExternalProviderCommand>
{
    public UnlinkExternalProviderCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.ProviderName)
            .NotEmpty()
            .WithMessage("Provider name is required")
            .MaximumLength(50)
            .WithMessage("Provider name cannot exceed 50 characters");

        RuleFor(x => x.ProviderId)
            .NotEmpty()
            .WithMessage("Provider ID is required")
            .MaximumLength(256)
            .WithMessage("Provider ID cannot exceed 256 characters");
    }
}
