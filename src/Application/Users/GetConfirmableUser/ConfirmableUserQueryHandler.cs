using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.GetConfirmableUser;

internal sealed class ConfirmableUserQueryHandler(IApplicationDbContext dbContext) : IQueryHandler<ConfirmableUserQuery, ConfirmableUserResponse>
{
    public async Task<Result<ConfirmableUserResponse>> Handle(ConfirmableUserQuery request, CancellationToken cancellationToken)
    {
        var normalizedInput = request.EmailOrUserName.ToLowerInvariant();
        var result =  await dbContext.Users.Where(user => user.Email.Value == normalizedInput || user.UserName.Value == request.EmailOrUserName)
            .Select(user => new ConfirmableUserResponse(true, user.EmailConfirmed)).FirstOrDefaultAsync(cancellationToken);

        return result ?? new ConfirmableUserResponse(false, false);
    }
}
