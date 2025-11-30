using System.Security.Claims;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Auth;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ConfirmEmail;

internal sealed class ConfirmEmailCommandHandler(
    IJwtTokenService jwtTokenService,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<ConfirmEmailCommand>
{
    public async Task<Result> Handle(ConfirmEmailCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Validate the email confirmation token using JWT service
        var tokenValidationResult = jwtTokenService.ValidateToken(command.Token);
        if (tokenValidationResult.IsFailure)
            return Result.Failure(AuthErrors.InvalidToken());

        // 2. Extract user ID from token claims
        var principal = tokenValidationResult.Value;
        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrWhiteSpace(userId) || !Guid.TryParse(userId, out var userGuid))
            return Result.Failure(AuthErrors.InvalidToken());

        // 3. Get user from repository
        var user = await userRepository.GetByIdAsync(userGuid, cancellationToken);
        if (user is null)
            return Result.Failure(AuthErrors.InvalidToken());

        // 4. Check if email is already confirmed
        if (user.EmailConfirmed)
            return Result.Success(); // Already confirmed, no need to fail

        // 5. Confirm email using domain business logic
        var confirmResult = user.ConfirmEmail();
        if (confirmResult.IsFailure)
            return confirmResult;

        // 6. Save changes to database
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success();
    }
}
