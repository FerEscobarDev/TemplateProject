using TemplateProject.Domain.Users;

namespace TemplateProject.Application.Abstractions.Services;

public interface ICryptographyService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
    string GenerateSecureToken();
    string Hash(string input);
}
