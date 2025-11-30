using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

/// <summary>
/// Domain service for authentication-related business logic and validation.
/// </summary>
public interface IAuthenticationDomainService
{
    /// <summary>
    /// Validates two-factor authentication using either a TOTP code or recovery code.
    /// </summary>
    /// <param name="user">The user attempting to authenticate.</param>
    /// <param name="twoFactorCode">Optional TOTP code from authenticator app.</param>
    /// <param name="recoveryCode">Optional recovery code as fallback.</param>
    /// <returns>Success if authentication is valid, failure otherwise.</returns>
    Result ValidateTwoFactorAuthentication(User user, string? twoFactorCode = null, string? recoveryCode = null);

    /// <summary>
    /// Uses a recovery code for two-factor authentication and returns updated recovery codes.
    /// </summary>
    /// <param name="user">The user using the recovery code.</param>
    /// <param name="recoveryCode">The recovery code to use.</param>
    /// <returns>Success with updated recovery codes string, failure if code is invalid.</returns>
    Result<string> UseRecoveryCode(User user, string recoveryCode);

    /// <summary>
    /// Validates if a user is eligible for password reset based on business rules.
    /// </summary>
    /// <param name="user">The user requesting password reset.</param>
    /// <returns>Success if user can reset password, failure with reason otherwise.</returns>
    Result ValidatePasswordResetEligibility(User user);

    /// <summary>
    /// Validates if a password meets the credentials policy requirements.
    /// </summary>
    /// <param name="password">The password to validate.</param>
    /// <returns>Success if password meets policy, failure with reason otherwise.</returns>
    Result ValidateCredentialsPolicy(string password);
}
