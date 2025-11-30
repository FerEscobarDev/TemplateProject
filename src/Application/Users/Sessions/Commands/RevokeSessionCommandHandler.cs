using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Sessions.Commands;

internal sealed class RevokeSessionCommandHandler(
    IUserRepository userRepository,
    IRefreshTokensRepository refreshTokensRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RevokeSessionCommand>
{
    public async Task<Result> Handle(RevokeSessionCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Get the session to revoke
        var session = await refreshTokensRepository.GetByIdAsync(command.SessionId, cancellationToken);
        if (session is null)
            return Result.Failure(Error.NotFound("Sessions.NotFound", "Session not found."));

        // 3. Verify the session belongs to the user
        if (session.UserId != command.UserId)
            return Result.Failure(Error.Problem(
                "Users.Sessions.SessionNotOwned",
                "The session does not belong to the specified user."));

        // 4. Check if session is already revoked
        if (session.Revoked)
            return Result.Failure(Error.Problem(
                "Users.Sessions.SessionAlreadyRevoked",
                "The session has already been revoked."));

        // 5. Revoke the session
        session.Revoke(command.Reason ?? "Manual revocation by user");

        // 6. Update the session in repository
        refreshTokensRepository.Update(session);

        // TODO: Add domain event for session revocation when User aggregate is enhanced

        // 7. Save changes
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
