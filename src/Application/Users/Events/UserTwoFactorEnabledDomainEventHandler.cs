using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.Users.Events;

internal sealed class UserTwoFactorEnabledDomainEventHandler(
    IEmailService emailService,
    ILogger<UserTwoFactorEnabledDomainEventHandler> logger) : IDomainEventHandler<UserTwoFactorEnabledDomainEvent>
{
    public async Task Handle(UserTwoFactorEnabledDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Two-factor authentication enabled for user: UserId = {UserId}, Email = {Email}",
            domainEvent.UserId,
            domainEvent.Email);

        const string subject = "Two-Factor Authentication Enabled";
        const string body = """
            <h2>Two-Factor Authentication Enabled</h2>
            <p>Hello,</p>
            <p>Two-factor authentication has been successfully enabled on your account for added security.</p>
            <p>If you did not enable this feature, please contact our support team immediately.</p>
            <p>Best regards,<br>TemplateProject Security Team</p>
            """;

        try
        {
            await emailService.SendAsync(domainEvent.Email, subject, body);

            logger.LogInformation(
                "Two-factor authentication notification email sent to {Email}",
                domainEvent.Email);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to send two-factor authentication notification email to {Email}",
                domainEvent.Email);
        }
    }
}
