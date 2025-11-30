using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Register;

internal sealed class RegisterUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IUnitOfWork unitOfWork,
        IAuthEmailSender authEmailSender,
        IConfiguration configuration,
        IJwtTokenService jwtTokenService) : ICommandHandler<RegisterUserCommand, Guid>
{

    public async Task<Result<Guid>> Handle(RegisterUserCommand regenerateRecoveriCodesCommand, CancellationToken cancellationToken = default)
    {
        var passwordHash = passwordHasher.HashPassword(null!, regenerateRecoveriCodesCommand.Password);

        var userResult = User.Create(
            regenerateRecoveriCodesCommand.FirstName,
            regenerateRecoveriCodesCommand.LastName,
            regenerateRecoveriCodesCommand.UserName,
            regenerateRecoveriCodesCommand.Email,
            passwordHash);

        if (userResult.IsFailure)
            return Result.Failure<Guid>(userResult.Error);

        var user = userResult.Value;

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = jwtTokenService.GenerateEmailConfirmationToken(user);
        var confirmationLink = $"{configuration["Frontend:BaseUrl"]}/confirm-email?token={token}";

        await authEmailSender.SendConfirmationLinkAsync(user, user.Email.Value, confirmationLink);

        return user.Id;
    }
}
