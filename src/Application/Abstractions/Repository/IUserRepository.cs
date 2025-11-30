using TemplateProject.Domain.Users;
using TemplateProject.SharedKernel;

namespace TemplateProject.Application.Abstractions.Repository;

/// <summary>
/// User Repository - Focused on WRITE operations for Command Handlers.
/// For READ operations in Query Handlers, use IApplicationDbContext directly for better performance.
/// </summary>
public interface IUserRepository
{
    // Core write operations for Command Handlers
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);

    // Read operations needed by Command Handlers (domain model loading)
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailOrUsernameAsync(string emailOrUsername, CancellationToken cancellationToken = default);

    // Specification-based queries for complex domain logic in Command Handlers
    Task<User?> FindAsync(Specification<User> specification, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> FindManyAsync(Specification<User> specification, CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(Specification<User> specification, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Specification<User> specification, CancellationToken cancellationToken = default);
}
