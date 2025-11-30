using System.Security.Claims;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Services;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user);
    string GenerateEmailConfirmationToken(User user);
    string GeneratePasswordResetToken(Guid userId);
    Result<ClaimsPrincipal> ValidateToken(string token);
    int GetExpirationSeconds();
}
