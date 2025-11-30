using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Infrastructure.Persistence.Context;

namespace TemplateProject.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for UserPermission entity operations.
/// Provides data access methods for user permission grants following the repository pattern.
/// </summary>
public class UserPermissionRepository : IUserPermissionRepository
{
    private readonly ApplicationDbContext _context;

    public UserPermissionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserPermission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .FirstOrDefaultAsync(up => up.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<UserPermission>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .OrderByDescending(up => up.GrantedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserPermission>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .Where(up => up.UserId == userId && up.IsActive)
            .OrderByDescending(up => up.GrantedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserPermission?> GetActiveUserPermissionAsync(Guid userId, string permissionName, string permissionCategory, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .FirstOrDefaultAsync(up => 
                up.UserId == userId && 
                up.Permission.Name == permissionName && 
                up.Permission.Category == permissionCategory && 
                up.IsActive, 
                cancellationToken);
    }

    public async Task<bool> HasActivePermissionAsync(Guid userId, string permissionName, string permissionCategory, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .AnyAsync(up => 
                up.UserId == userId && 
                up.Permission.Name == permissionName && 
                up.Permission.Category == permissionCategory && 
                up.IsActive, 
                cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetUserPermissionNamesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .Where(up => up.UserId == userId && up.IsActive)
            .Select(up => up.Permission.Name)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserPermission>> GetByCategoryAsync(Guid userId, string category, CancellationToken cancellationToken = default)
    {
        return await _context.UserPermissions
            .Where(up => up.UserId == userId && up.Permission.Category == category && up.IsActive)
            .OrderByDescending(up => up.GrantedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(UserPermission userPermission, CancellationToken cancellationToken = default)
    {
        await _context.UserPermissions.AddAsync(userPermission, cancellationToken);
    }

    public Task UpdateAsync(UserPermission userPermission, CancellationToken cancellationToken = default)
    {
        _context.UserPermissions.Update(userPermission);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(UserPermission userPermission, CancellationToken cancellationToken = default)
    {
        _context.UserPermissions.Remove(userPermission);
        return Task.CompletedTask;
    }
}
