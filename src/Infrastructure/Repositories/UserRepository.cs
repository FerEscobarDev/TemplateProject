using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Specifications;
using TemplateProject.Infrastructure.Persistence.Context;
using TemplateProject.SharedKernel;

namespace TemplateProject.Infrastructure.Repositories;

/// <summary>
/// User Repository - Focused on WRITE operations for Command Handlers.
/// Query Handlers should use IApplicationDbContext directly for better performance.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Core write operations
    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(cancellationToken);
    }

    // Read operations for Command Handlers (loading domain models)
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users.FindAsync(id, cancellationToken);
    }

    public async Task<User?> GetByEmailOrUsernameAsync(string emailOrUsername, CancellationToken cancellationToken = default)
    {
        var emailSpec = new UsersByEmailSpecification(emailOrUsername);
        var usernameSpec = new UsersByUserNameSpecification(emailOrUsername);
        var specification = emailSpec | usernameSpec;
        return await FindAsync(specification, cancellationToken);
    }

    // Specification-based queries for complex domain logic in Command Handlers
    public async Task<User?> FindAsync(Specification<User> specification, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(specification.ToExpression())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<User>> FindManyAsync(Specification<User> specification, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Where(specification.ToExpression())
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(Specification<User> specification, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AnyAsync(specification.ToExpression(), cancellationToken);
    }

    public async Task<int> CountAsync(Specification<User> specification, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .CountAsync(specification.ToExpression(), cancellationToken);
    }
}
