using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Infrastructure.Persistence.Context;
using Testcontainers.PostgreSql;

namespace TemplateProject.Integration.Tests.Infrastructure;

/// <summary>
/// Custom WebApplicationFactory for integration tests with Testcontainers PostgreSQL database.
/// This factory configures the test environment with a real PostgreSQL database running in Docker.
/// </summary>
public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer;

    public IntegrationTestWebAppFactory()
    {
        // Configure Testcontainers PostgreSQL database
        _dbContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("TemplateProject_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .WithCleanUp(true)
            .Build();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Configure test settings
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Add test-specific JWT configuration
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "test-secret-key-that-is-long-enough-for-security-requirements-minimum-32-characters",
                ["JwtSettings:Issuer"] = "TemplateProject_test",
                ["JwtSettings:Audience"] = "TemplateProject_test_users",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "5",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7",
                ["JwtSettings:ConfirmEmailTokenExpirationMinutes"] = "15",
                ["JwtSettings:ResetPasswordTokenExpirationMinutes"] = "10",
                ["Frontend:BaseUrl"] = "http://localhost:3000"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            // Remove the existing ApplicationDbContext registration
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

            // Add ApplicationDbContext with test PostgreSQL connection string
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseNpgsql(_dbContainer.GetConnectionString())
                       .UseSnakeCaseNamingConvention();
            });

            // Replace real email service with fake implementation for tests
            services.RemoveAll(typeof(IEmailService));
            services.AddSingleton<IEmailService, FakeEmailService>();

            // Replace real Google OAuth service with fake implementation for tests
            services.RemoveAll(typeof(IGoogleAuthService));
            services.AddSingleton<IGoogleAuthService, FakeGoogleAuthService>();

            // Build service provider to apply migrations
            var serviceProvider = services.BuildServiceProvider();
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Apply migrations to create database schema
            dbContext.Database.Migrate();
        });

        // Set environment to Testing
        builder.UseEnvironment("Testing");
    }

    /// <summary>
    /// Initialize async - starts the PostgreSQL container.
    /// Called before any tests run.
    /// </summary>
    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    /// <summary>
    /// Dispose async - stops and cleans up the PostgreSQL container.
    /// Called after all tests complete.
    /// </summary>
    public new async Task DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }

    /// <summary>
    /// Resets the database to a clean state between tests.
    /// Deletes all data from tables while preserving schema.
    /// </summary>
    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Delete all data from tables (in correct order to respect foreign keys)
        await dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE refresh_tokens, user_permissions, user_roles, external_identities, users RESTART IDENTITY CASCADE");
    }
}
