using TemplateProject.Application.Abstractions.Services;

namespace TemplateProject.Integration.Tests.Infrastructure;

/// <summary>
/// Fake email service implementation for integration tests.
/// Does not actually send emails, but simulates successful email delivery.
/// </summary>
public class FakeEmailService : IEmailService
{
    public Task SendAsync(string toEmail, string subject, string body)
    {
        // Simulate successful email send without actually sending
        // In real tests, you could log or store these for verification if needed
        return Task.CompletedTask;
    }
}
