using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.Infrastructure.Persistence.Context;

namespace TemplateProject.Integration.Tests.Infrastructure;

/// <summary>
/// Base class for integration tests providing common setup and helper methods.
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<IntegrationTestWebAppFactory>, IAsyncLifetime
{
    protected readonly IntegrationTestWebAppFactory Factory;
    protected readonly HttpClient Client;
    protected readonly ApplicationDbContext DbContext;
    protected readonly ICryptographyService CryptographyService;
    protected readonly IJwtTokenService JwtTokenService;

    protected static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    protected IntegrationTestBase(IntegrationTestWebAppFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();

        // Get scoped services
        var scope = factory.Services.CreateScope();
        DbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        CryptographyService = scope.ServiceProvider.GetRequiredService<ICryptographyService>();
        JwtTokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
    }

    /// <summary>
    /// Called before each test runs - resets database to clean state.
    /// </summary>
    public async Task InitializeAsync()
    {
        await Factory.ResetDatabaseAsync();
    }

    /// <summary>
    /// Called after each test completes.
    /// </summary>
    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    #region Helper Methods

    /// <summary>
    /// Seeds a user in the database for testing.
    /// </summary>
    protected async Task<User> SeedUserAsync(
        string email = "test@example.com",
        string username = "testuser",
        string password = "Password123!",
        string firstName = "Test",
        string lastName = "User",
        bool isEmailConfirmed = true,
        bool isActive = true)
    {
        // Create user using factory method
        var userResult = User.Create(
            firstName,
            lastName,
            username,
            email,
            string.Empty // Temporary password hash, will be set below
        );

        if (userResult.IsFailure)
            throw new InvalidOperationException($"Failed to create test user: {userResult.Error.Code}");

        var user = userResult.Value;

        // Set the actual password hash using CryptographyService
        var passwordHash = CryptographyService.HashPassword(user, password);
        user.UpdatePassword(passwordHash);

        if (isEmailConfirmed)
        {
            user.ConfirmEmail();
        }

        if (!isActive)
        {
            user.Deactivate();
        }

        DbContext.Users.Add(user);
        await DbContext.SaveChangesAsync();

        return user;
    }

    /// <summary>
    /// Finds a user by email in the database.
    /// </summary>
    protected async Task<User?> FindUserByEmailAsync(string email)
    {
        return await DbContext.Users
            .FirstOrDefaultAsync(u => u.Email.Value == email);
    }

    /// <summary>
    /// Finds a user by username in the database.
    /// </summary>
    protected async Task<User?> FindUserByUsernameAsync(string username)
    {
        return await DbContext.Users
            .FirstOrDefaultAsync(u => u.UserName.Value == username);
    }

    /// <summary>
    /// Posts a JSON request and returns the deserialized response.
    /// </summary>
    protected async Task<TResponse?> PostJsonAsync<TResponse>(string url, object request)
    {
        var response = await Client.PostAsJsonAsync(url, request);
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<TResponse>(content, JsonOptions);
    }

    /// <summary>
    /// Adds an authorization header to the HTTP client.
    /// </summary>
    protected void SetAuthorizationHeader(string token)
    {
        Client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Clears the authorization header from the HTTP client.
    /// </summary>
    protected void ClearAuthorizationHeader()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    #endregion
}
