using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Persistence;
using TemplateProject.Domain.Users.Services;

namespace TemplateProject.Infrastructure.Services;

internal class UserUniquenessChecker : IUserUniquenessChecker
{
    private readonly IApplicationDbContext _context;

    public UserUniquenessChecker(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsEmailUniqueAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.ToLowerInvariant();
        return !await _context.Users
            .AnyAsync(u => u.Email.Value == normalizedEmail, cancellationToken);
    }

    public async Task<bool> IsUserNameUniqueAsync(string userName, CancellationToken cancellationToken = default)
    {
        return !await _context.Users
            .AnyAsync(u => u.UserName.Value == userName, cancellationToken);
    }

    public async Task<bool> IsEmailUniqueAsync(string email, Guid excludeUserId, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.ToLowerInvariant();
        return !await _context.Users
            .AnyAsync(u => u.Email.Value == normalizedEmail && u.Id != excludeUserId, cancellationToken);
    }

    public async Task<bool> IsUserNameUniqueAsync(string userName, Guid excludeUserId, CancellationToken cancellationToken = default)
    {
        return !await _context.Users
            .AnyAsync(u => u.UserName.Value == userName && u.Id != excludeUserId, cancellationToken);
    }
}
