using System.Web;
using Microsoft.Extensions.Configuration;
using OtpNet;
using TemplateProject.Application.Abstractions.Services;

namespace TemplateProject.Infrastructure.Services;

public class TwoFactorService(IConfiguration configuration) : ITwoFactorService
{
    public string GenerateSecretKey()
    {
        var key = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(key);
    }

    public string GenerateQrCodeUri(string email, string secretKey)
    {
        var issuer = configuration["AppName"] ?? "TemplateProject";
        var encodedEmail = HttpUtility.UrlEncode(email);
        var encodedIssuer = HttpUtility.UrlEncode(issuer);

        return $"otpauth://totp/{encodedIssuer}:{encodedEmail}?secret={secretKey}&issuer={encodedIssuer}&digits=6";
    }

    public bool ValidateTwoFactorCode(string secretKey, string code)
    {
        var totp = new Totp(Base32Encoding.ToBytes(secretKey));
        return totp.VerifyTotp(code, out _, VerificationWindow.RfcSpecifiedNetworkDelay);
    }

    public string[] GenerateRecoveryCodes(int count = 5)
    {
        return Enumerable.Range(0, count)
            .Select(_ => Guid.NewGuid().ToString("N")[..8].ToUpper())
            .ToArray();
    }
}
