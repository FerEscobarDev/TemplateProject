using TemplateProject.SharedKernel;

namespace TemplateProject.Domain.Users.Services;

public class AuthenticationDomainService(ITotpValidator totpValidator) : IAuthenticationDomainService
{
    public Result ValidateTwoFactorAuthentication(User user, string? twoFactorCode = null, string? recoveryCode = null)
    {
        if (!user.TwoFactorEnabled)
        {
            return Result.Failure(UserErrors.TwoFactorNotEnabled());
        }

        if (string.IsNullOrWhiteSpace(user.TwoFactorSecretKey))
        {
            return Result.Failure(Error.Problem(
                "Users.TwoFactor.NoSecretKey", 
                "Two-factor authentication secret key is not configured."));
        }

        // Validate TOTP code if provided
        if (!string.IsNullOrWhiteSpace(twoFactorCode))
        {
            var isValidTotp = totpValidator.ValidateTotp(user.TwoFactorSecretKey, twoFactorCode);
            if (isValidTotp)
            {
                return Result.Success();
            }
        }

        // Validate recovery code if provided
        if (!string.IsNullOrWhiteSpace(recoveryCode))
        {
            return ValidateRecoveryCode(user, recoveryCode);
        }

        return Result.Failure(Error.Problem(
            "Users.TwoFactor.InvalidCode", 
            "Invalid two-factor authentication code or recovery code."));
    }

    public Result<string> UseRecoveryCode(User user, string recoveryCode)
    {
        if (!user.TwoFactorEnabled)
        {
            return Result.Failure<string>(UserErrors.TwoFactorNotEnabled());
        }

        var validationResult = ValidateRecoveryCode(user, recoveryCode);
        if (validationResult.IsFailure)
        {
            return Result.Failure<string>(validationResult.Error);
        }

        // Remove the used recovery code and return the updated codes
        var recoveryCodes = ParseRecoveryCodes(user.TwoFactorRecoveryCodes);
        recoveryCodes.Remove(recoveryCode.Trim());
        var newRecoveryCodes = SerializeRecoveryCodes(recoveryCodes);

        return Result.Success(newRecoveryCodes);
    }

    public Result ValidatePasswordResetEligibility(User user)
    {
        if (!user.IsActive)
        {
            return Result.Failure(Error.Problem(
                "Users.PasswordReset.InactiveUser", 
                "Cannot reset password for inactive user."));
        }

        if (!user.EmailConfirmed)
        {
            return Result.Failure(Error.Problem(
                "Users.PasswordReset.EmailNotConfirmed", 
                "Cannot reset password for user with unconfirmed email."));
        }

        return Result.Success();
    }

    public Result ValidateCredentialsPolicy(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return Result.Failure(Error.Problem(
                "Users.Credentials.EmptyPassword", 
                "Password cannot be empty."));
        }

        // Add additional password policy validation here if needed
        if (password.Length < 8)
        {
            return Result.Failure(Error.Problem(
                "Users.Credentials.WeakPassword", 
                "Password must be at least 8 characters long."));
        }

        return Result.Success();
    }

    private Result ValidateRecoveryCode(User user, string recoveryCode)
    {
        if (string.IsNullOrWhiteSpace(user.TwoFactorRecoveryCodes))
        {
            return Result.Failure(Error.Problem(
                "Users.TwoFactor.NoRecoveryCodes", 
                "No recovery codes are configured."));
        }

        var recoveryCodes = ParseRecoveryCodes(user.TwoFactorRecoveryCodes);
        
        if (!recoveryCodes.Contains(recoveryCode.Trim()))
        {
            return Result.Failure(Error.Problem(
                "Users.TwoFactor.InvalidRecoveryCode", 
                "Invalid recovery code."));
        }

        return Result.Success();
    }

    private List<string> ParseRecoveryCodes(string? rawCodes)
    {
        if (string.IsNullOrWhiteSpace(rawCodes))
        {
            return new List<string>();
        }

        return rawCodes
            .Trim('[', ']')
            .Replace("\"", "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(c => c.Trim())
            .ToList();
    }

    private string SerializeRecoveryCodes(List<string> recoveryCodes)
    {
        return $"[{string.Join(",", recoveryCodes.Select(code => $"\"{code}\""))}]";
    }
}
