using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;
    private readonly JwtSecurityTokenHandler _tokenHandler;
    private readonly SymmetricSecurityKey _key;
    private readonly string _issuer;
    private readonly string _audience;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
        _tokenHandler = new JwtSecurityTokenHandler();
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]!));
        _issuer = _configuration["JwtSettings:Issuer"]!;
        _audience = _configuration["JwtSettings:Audience"]!;
    }

    public string GenerateAccessToken(User user)
    {
        var expiration = DateTime.UtcNow.AddMinutes(GetAccessTokenExpirationMinutes());

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Email, user.Email)
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: expiration,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        );

        return _tokenHandler.WriteToken(token);
    }

    public string GenerateEmailConfirmationToken(User user)
    {
        var expiration = DateTime.UtcNow.AddMinutes(GetConfirmEmailTokenExpirationMinutes());

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: expiration,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        );

        return _tokenHandler.WriteToken(token);
    }

    public string GeneratePasswordResetToken(Guid userId)
    {
        var expiration = DateTime.UtcNow.AddMinutes(GetResetPasswordTokenExpirationMinutes());

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: expiration,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        );

        return _tokenHandler.WriteToken(token);
    }

    public Result<ClaimsPrincipal> ValidateToken(string token)
    {
        try
        {
            var principal = _tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidIssuer = _issuer,
                ValidAudience = _audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _key
            }, out _);

            return Result.Success(principal);
        }
        catch (SecurityTokenExpiredException)
        {
            return Result.Failure<ClaimsPrincipal>(Error.Problem("Auth.TokenExpired", "Token has expired"));
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            return Result.Failure<ClaimsPrincipal>(Error.Problem("Auth.InvalidSignature", "Invalid token signature"));
        }
        catch (SecurityTokenValidationException ex)
        {
            return Result.Failure<ClaimsPrincipal>(Error.Problem("Auth.InvalidToken", $"Invalid token: {ex.Message}"));
        }
        catch (Exception)
        {
            return Result.Failure<ClaimsPrincipal>(Error.Problem("Auth.InvalidToken", "Invalid token"));
        }
    }

    public int GetExpirationSeconds()
    {
        return GetAccessTokenExpirationMinutes() * 60;
    }

    private int GetAccessTokenExpirationMinutes()
    {
        return int.Parse(_configuration["JwtSettings:AccessTokenExpirationMinutes"] ?? "30");
    }

    private int GetConfirmEmailTokenExpirationMinutes()
    {
        return int.Parse(_configuration["JwtSettings:ConfirmEmailTokenExpirationMinutes"] ?? "15");
    }

    private int GetResetPasswordTokenExpirationMinutes()
    {
        return int.Parse(_configuration["JwtSettings:ResetPasswordTokenExpirationMinutes"] ?? "10");
    }
}
