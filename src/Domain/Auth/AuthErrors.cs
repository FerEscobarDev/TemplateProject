using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Auth;

public static class AuthErrors
{
    public static Error InvalidCredentials() => Error.Validation(
        "Users.InvalidCredentials",
        "The provided credentials are invalid.");

    public static Error TwoAuthenticationRequired() => Error.Validation(
        "Users.TwoFactorAuthenticationRequired",
        "Two-factor authentication is required.");

    public static Error InvalidTwoFactorCode() => Error.Validation(
        "Users.InvalidTwoFactorCode",
        "The provided two-factor code is invalid. Please try again or use a recovery code."
    );

    public static Error TwoFactorNotEnabled() => Error.Validation(
        "Users.TwoFactorAuthenticationNotEnabled",
        "Two-factor authentication is not enabled for this user."
    );
    public static Error RecoveryCodesNotFound() => Error.Validation(
        "Users.RecoveryCodesNotFound",
        "No recovery codes found for this user. Please ensure two-factor authentication is enabled."
    );

    public static Error InvalidToken() => Error.Validation(
        "Users.InvalidToken",
        "The provided token is invalid or has expired."
    );

    public static Error AccountLockedOut(int remainingMinutes) => Error.Validation(
        "Users.AccountLockedOut",
        $"Account is locked due to too many failed login attempts. Please try again in {remainingMinutes} minute(s)."
    );
}
