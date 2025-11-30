using FluentValidation;

namespace TemplateProject.Application.Users.SocialAuth.GoogleLogin;

/// <summary>
/// Validator for GoogleLoginCommand.
/// </summary>
internal sealed class GoogleLoginCommandValidator : AbstractValidator<GoogleLoginCommand>
{
    public GoogleLoginCommandValidator()
    {
        RuleFor(x => x.GoogleIdToken)
            .NotEmpty()
            .WithMessage("Google ID token is required")
            .MaximumLength(2048)
            .WithMessage("Google ID token is too long");

        RuleFor(x => x.DeviceType)
            .MaximumLength(50)
            .WithMessage("Device type cannot exceed 50 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.DeviceType));

        RuleFor(x => x.OperatingSystem)
            .MaximumLength(100)
            .WithMessage("Operating system cannot exceed 100 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.OperatingSystem));

        RuleFor(x => x.Browser)
            .MaximumLength(100)
            .WithMessage("Browser cannot exceed 100 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Browser));

        RuleFor(x => x.UserAgent)
            .MaximumLength(500)
            .WithMessage("User agent cannot exceed 500 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.UserAgent));

        RuleFor(x => x.IpAddress)
            .MaximumLength(45)
            .WithMessage("IP address cannot exceed 45 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.IpAddress));
    }
}
