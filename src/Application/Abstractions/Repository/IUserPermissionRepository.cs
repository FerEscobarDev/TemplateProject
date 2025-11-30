using TemplateProject.Domain.Users.Entities;

namespace TemplateProject.Application.Abstractions.Repository;

public interface IUserPermissionRepository
{
    Task<UserPermission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPermission>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPermission>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserPermission?> GetActiveUserPermissionAsync(Guid userId, string permissionName, string permissionCategory, CancellationToken cancellationToken = default);
    Task<bool> HasActivePermissionAsync(Guid userId, string permissionName, string permissionCategory, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetUserPermissionNamesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPermission>> GetByCategoryAsync(Guid userId, string category, CancellationToken cancellationToken = default);
    Task AddAsync(UserPermission userPermission, CancellationToken cancellationToken = default);
    Task UpdateAsync(UserPermission userPermission, CancellationToken cancellationToken = default);
    Task DeleteAsync(UserPermission userPermission, CancellationToken cancellationToken = default);
}
