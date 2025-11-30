namespace TemplateProject.Domain.Users.Services;

public interface ITotpValidator
{
    bool ValidateTotp(string secretKey, string twoFactorCode);
}
