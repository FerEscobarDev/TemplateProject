using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Events;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.Sessions.Commands;

internal sealed class RevokeAllSessionsCommandHandler(
    IUserRepository userRepository,
    IRefreshTokensRepository refreshTokensRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RevokeAllSessionsCommand>
{
    public async Task<Result> Handle(RevokeAllSessionsCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(UserErrors.NotFound(command.UserId));

        // 2. Get all active sessions for the user
        var activeSessions = await refreshTokensRepository.GetActiveByUserIdAsync(command.UserId, cancellationToken);
        
        if (!activeSessions.Any())
        {
            // No active sessions to revoke
            return Result.Success();
        }

        // 3. Filter out the exception session if specified
        var sessionsToRevoke = activeSessions;
        if (command.ExceptSessionId.HasValue)
        {
            sessionsToRevoke = activeSessions.Where(s => s.Id != command.ExceptSessionId.Value).ToList();
        }

        if (!sessionsToRevoke.Any())
        {
            // No sessions to revoke after filtering
            return Result.Success();
        }

        // 4. Revoke all sessions
        var reason = command.Reason ?? "Revoke all sessions requested by user";

        foreach (var session in sessionsToRevoke)
        {
            if (!session.Revoked)
            {
                session.Revoke(reason);
                refreshTokensRepository.Update(session);
            }
        }

        // TODO: Add domain events for session revocation when User aggregate is enhanced

        // 5. Save changes
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
