using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Application.Abstractions.Repository;

public interface IUserRoleRepository
{
    Task<UserRole?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserRole>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserRole>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserRole?> GetActiveUserRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default);
    Task<bool> HasActiveRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetUserRoleNamesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(UserRole userRole, CancellationToken cancellationToken = default);
    Task UpdateAsync(UserRole userRole, CancellationToken cancellationToken = default);
    Task DeleteAsync(UserRole userRole, CancellationToken cancellationToken = default);
}
