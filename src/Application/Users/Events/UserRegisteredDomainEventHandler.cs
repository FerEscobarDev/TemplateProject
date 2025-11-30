using Microsoft.Extensions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users.Events;

namespace TemplateProject.Application.Users.Events;

internal sealed class UserRegisteredDomainEventHandler(
    IUserRepository userRepository,
    IJwtTokenService jwtTokenService,
    IAuthEmailSender authEmailSender,
    IConfiguration configuration) : IDomainEventHandler<UserRegisteredDomainEvent>
{
    public async Task Handle(UserRegisteredDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(domainEvent.UserId, cancellationToken);

        if (user is null)
            return;

        var token = jwtTokenService.GenerateEmailConfirmationToken(user);
        var confirmationLink = $"{configuration["Frontend:BaseUrl"]}/confirm-email?token={token}";

        await authEmailSender.SendConfirmationLinkAsync(user, domainEvent.Email, confirmationLink);
    }
}
