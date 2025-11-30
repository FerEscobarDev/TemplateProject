using OtpNet;
using TemplateProject.Domain.Users.Services;

namespace TemplateProject.Infrastructure.Services;

public class TotpValidator : ITotpValidator
{
    public bool ValidateTotp(string secretKey, string twoFactorCode)
    {
        try
        {
            var totp = new Totp(Base32Encoding.ToBytes(secretKey));
            return totp.VerifyTotp(twoFactorCode.Trim(), out _, new VerificationWindow(2, 2));
        }
        catch
        {
            return false;
        }
    }
}
