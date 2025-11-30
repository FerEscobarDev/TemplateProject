using FluentValidation;

namespace TemplateProject.Application.Users.SocialAuth.LinkExternalProvider;

/// <summary>
/// Validator for LinkExternalProviderCommand.
/// </summary>
internal sealed class LinkExternalProviderCommandValidator : AbstractValidator<LinkExternalProviderCommand>
{
    public LinkExternalProviderCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.ProviderName)
            .NotEmpty()
            .WithMessage("Provider name is required")
            .MaximumLength(50)
            .WithMessage("Provider name cannot exceed 50 characters")
            .Must(BeValidProviderName)
            .WithMessage("Invalid provider name. Supported providers: google");

        RuleFor(x => x.GoogleIdToken)
            .NotEmpty()
            .WithMessage("Google ID token is required")
            .MaximumLength(2048)
            .WithMessage("Google ID token is too long")
            .When(x => x.ProviderName?.Equals("google", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool BeValidProviderName(string? providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
            return false;

        var supportedProviders = new[] { "google" }; // Future: Add "facebook", "microsoft", etc.
        return supportedProviders.Contains(providerName.ToLowerInvariant());
    }
}
