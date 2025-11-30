using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.SocialAuth.GetLinkedProviders;

/// <summary>
/// Handler for getting linked external providers query.
/// Uses hybrid CQRS approach with direct DbContext access for optimized read performance.
/// </summary>
internal sealed class GetLinkedProvidersQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetLinkedProvidersQuery, LinkedProvidersResponse>
{
    public async Task<Result<LinkedProvidersResponse>> Handle(
        GetLinkedProvidersQuery query,
        CancellationToken cancellationToken = default)
    {
        // Query user with external identities using direct DbContext for optimal performance
        var userResult = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == query.UserId)
            .Select(u => new
            {
                u.Id,
                u.PasswordHash,
                ExternalIdentities = u.ExternalIdentities
                    .Where(ei => ei.IsActive && ei.UnlinkedAt == null)
                    .Select(ei => new LinkedProviderDto
                    {
                        ExternalIdentityId = ei.Id,
                        ProviderName = ei.Provider.ProviderName,
                        ProviderDisplayName = ei.Provider.DisplayName,
                        ExternalEmail = ei.ExternalEmail,
                        ExternalName = ei.ExternalName,
                        LinkedAt = ei.LinkedAt,
                        LastUsedAt = ei.LastUsedAt,
                        IsActive = ei.IsActive
                    })
                    .OrderByDescending(ei => ei.LastUsedAt)
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (userResult == null)
            return Result.Failure<LinkedProvidersResponse>(UserErrors.NotFound(query.UserId));

        // Determine if user has a password set
        var hasPassword = !string.IsNullOrWhiteSpace(userResult.PasswordHash);

        // User can unlink providers if they have a password OR have more than 1 linked provider
        var canUnlinkProviders = hasPassword || userResult.ExternalIdentities.Count > 1;

        var response = new LinkedProvidersResponse
        {
            UserId = userResult.Id,
            LinkedProviders = userResult.ExternalIdentities,
            HasPassword = hasPassword,
            CanUnlinkProviders = canUnlinkProviders
        };

        return Result.Success(response);
    }
}
