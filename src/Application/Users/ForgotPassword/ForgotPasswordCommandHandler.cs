using Microsoft.Extensions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.ValueObjects;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler(
        IConfiguration configuration,
        IJwtTokenService jwtTokenService,
        IAuthEmailSender authEmailSender,
        IUserRepository userRepository) : ICommandHandler<ForgotPasswordCommand>
{

    public async Task<Result> Handle(ForgotPasswordCommand command, CancellationToken cancellationToken = default)
    {
        // Validate email format first
        var emailResult = Email.Create(command.Email);
        if (emailResult.IsFailure)
            return Result.Success(); // Don't reveal invalid email format

        var user = await userRepository.GetByEmailOrUsernameAsync(command.Email, cancellationToken);

        // Si el usuario no existe, no se devuelve un error para evitar revelar información sobre la existencia del usuario.
        if (user is null)
            return Result.Success();

        var token = jwtTokenService.GeneratePasswordResetToken(user.Id);
        var resetLink = $"{configuration["Frontend:BaseUrl"]}/reset-password?token={token}";

        await authEmailSender.SendPasswordResetLinkAsync(user, user.Email.Value, resetLink);

        return Result.Success();
    }
}
