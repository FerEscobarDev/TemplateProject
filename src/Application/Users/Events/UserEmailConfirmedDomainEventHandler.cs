using Microsoft.Extensions.Logging;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.Users.Events;

internal sealed class UserEmailConfirmedDomainEventHandler(
    ILogger<UserEmailConfirmedDomainEventHandler> logger) : IDomainEventHandler<UserEmailConfirmedDomainEvent>
{
    public Task Handle(UserEmailConfirmedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "User email confirmed: UserId = {UserId}, Email = {Email}",
            domainEvent.UserId,
            domainEvent.Email);

        // TODO: Add analytics tracking here if needed
        // Analytics.Track("user_email_confirmed", new {
        //     UserId = domainEvent.UserId,
        //     Email = domainEvent.Email,
        //     Timestamp = domainEvent.OccurredOn
        // });

        return Task.CompletedTask;
    }
}
