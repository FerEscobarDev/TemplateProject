using Microsoft.Extensions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ResendConfirmEmail;

public sealed class ResendConfirmationEmailCommandHandler(
        IAuthEmailSender authEmailSender,
        IJwtTokenService jwtTokenService,
        IConfiguration configuration,
        IUserRepository userRepository) : ICommandHandler<ResendConfirmationEmailCommand>
{
    public async Task<Result> Handle(ResendConfirmationEmailCommand command, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailOrUsernameAsync(command.Email, cancellationToken);

        if (user is null)
            return Result.Success();

        var token = jwtTokenService.GenerateEmailConfirmationToken(user);

        var link = $"{configuration["Frontend:BaseUrl"]}/confirm-email?token={token}";

        await authEmailSender.SendConfirmationLinkAsync(
            user,
            user.Email,
            link
        );

        return Result.Success();
    }
}
