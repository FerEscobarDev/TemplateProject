using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Messaging;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Users.GetUserAuthenticate;

internal sealed class GetUserAuthenticateByIdQueryHandler(IApplicationDbContext dbContext) : IQueryHandler<GetUserAuthenticateByIdQuery, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(GetUserAuthenticateByIdQuery query, CancellationToken cancellationToken)
    {
        var response = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == query.UserId)
            .Select(u => new UserResponse(
                u.Id,
                u.FirstName,
                u.LastName,
                u.UserName.Value,
                u.Email.Value))
            .FirstOrDefaultAsync(cancellationToken);

        if (response is null)
            return Result.Failure<UserResponse>(UserErrors.NotFound(query.UserId));

        return Result.Success(response);
    }
}
