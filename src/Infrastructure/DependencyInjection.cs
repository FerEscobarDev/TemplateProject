using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Infrastructure.Authorization;
using TemplateProject.Infrastructure.Persistence.Context;
using TemplateProject.Infrastructure.Repositories;
using TemplateProject.Infrastructure.Services;

namespace TemplateProject.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddServices()
            .AddDatabase(configuration)
            .AddAuthenticationInternal(configuration)
            .AddAuthorizationInternal();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
                   .UseSnakeCaseNamingConvention());

        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());
        
        services.AddScoped<IUnitOfWork>(provider => 
            provider.GetRequiredService<ApplicationDbContext>());

        return services;
    }

    private static IServiceCollection AddAuthenticationInternal(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAuthentication("Bearer")
            .AddJwtBearer("Bearer", options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["JwtSettings:Issuer"],
                    ValidAudience = configuration["JwtSettings:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["JwtSettings:SecretKey"]!))
                };
            });

        return services;
    }

    private static IServiceCollection AddAuthorizationInternal(this IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
        
        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IAuthEmailSender, AuthEmailSender>();

        services.AddScoped<ITwoFactorService, TwoFactorService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ICryptographyService, CryptographyService>();
        services.AddScoped<IPasswordHasher<Domain.Users.User>, PasswordHasher<Domain.Users.User>>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokensRepository, RefreshTokensRepository>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Rate Limiting
        services.AddMemoryCache();
        services.AddScoped<IRateLimitingService, RateLimitingService>();

        // Role and Permission Repositories
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IUserPermissionRepository, UserPermissionRepository>();

        // Domain Services
        services.AddScoped<Domain.Users.Services.IUserUniquenessChecker, UserUniquenessChecker>();
        services.AddScoped<Domain.Users.Services.ITotpValidator, TotpValidator>();
        services.AddScoped<Domain.Users.Services.UserDomainService>();
        services.AddScoped<Domain.Users.Services.IAuthenticationDomainService, Domain.Users.Services.AuthenticationDomainService>();
        services.AddScoped<Domain.Users.Services.IRoleAssignmentDomainService, Domain.Users.Services.RoleAssignmentDomainService>();
        services.AddScoped<Domain.Users.Services.ISocialAuthenticationDomainService, Domain.Users.Services.SocialAuthenticationDomainService>();

        // Google OAuth
        services.AddScoped<IGoogleAuthService, GoogleAuthService>();

        return services;
    }
}
