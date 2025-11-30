using System.Security.Claims;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Application.Abstractions.Services;
using TemplateProject.Domain.Auth;
using TemplateProject.Domain.Users.Services;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.ResetPassword;

internal sealed class ResetPasswordCommandHandler(
    IJwtTokenService jwtTokenService,
    ICryptographyService cryptographyService,
    IUserRepository userRepository,
    IAuthenticationDomainService authenticationDomainService,
    IUnitOfWork unitOfWork) : ICommandHandler<ResetPasswordCommand>
{
    public async Task<Result> Handle(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Validate password confirmation match
        if (command.NewPassword != command.ConfirmPassword)
            return Result.Failure(Error.Problem("Users.Password.Mismatch", "New password and confirmation password do not match"));

        // 2. Validate password policy using domain service
        var passwordPolicyResult = authenticationDomainService.ValidateCredentialsPolicy(command.NewPassword);
        if (passwordPolicyResult.IsFailure)
            return passwordPolicyResult;

        // 3. Validate the password reset token using JWT service
        var tokenValidationResult = jwtTokenService.ValidateToken(command.Token);
        if (tokenValidationResult.IsFailure)
            return Result.Failure(AuthErrors.InvalidToken());

        // 4. Extract user ID from token claims
        var principal = tokenValidationResult.Value;
        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrWhiteSpace(userId) || !Guid.TryParse(userId, out var userGuid))
            return Result.Failure(AuthErrors.InvalidToken());

        // 5. Get user from repository
        var user = await userRepository.GetByIdAsync(userGuid, cancellationToken);
        if (user is null)
            return Result.Failure(AuthErrors.InvalidToken());

        // 6. Validate user can reset password using domain business logic
        var canResetResult = user.CanResetPassword();
        if (canResetResult.IsFailure)
            return Result.Failure(canResetResult.Error);

        // 7. Additional domain validation for password reset eligibility
        var eligibilityResult = authenticationDomainService.ValidatePasswordResetEligibility(user);
        if (eligibilityResult.IsFailure)
            return eligibilityResult;

        // 8. Hash the new password using cryptography service
        var newPasswordHash = cryptographyService.HashPassword(user, command.NewPassword);

        // 9. Update password using domain business logic
        var updatePasswordResult = user.UpdatePassword(newPasswordHash);
        if (updatePasswordResult.IsFailure)
            return updatePasswordResult;

        // 10. Save changes to database
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success();
    }
}
