using Microsoft.EntityFrameworkCore;
using TemplateProject.Application.Abstractions.Repository;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Infrastructure.Persistence.Context;

namespace TemplateProject.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for UserRole entity operations.
/// Provides data access methods for user role assignments following the repository pattern.
/// </summary>
public class UserRoleRepository : IUserRoleRepository
{
    private readonly ApplicationDbContext _context;

    public UserRoleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<UserRole?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .FirstOrDefaultAsync(ur => ur.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<UserRole>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .OrderByDescending(ur => ur.AssignedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserRole>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .Where(ur => ur.UserId == userId && ur.IsActive)
            .OrderByDescending(ur => ur.AssignedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserRole?> GetActiveUserRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .FirstOrDefaultAsync(ur => 
                ur.UserId == userId && 
                ur.Role.Name == roleName && 
                ur.IsActive, 
                cancellationToken);
    }

    public async Task<bool> HasActiveRoleAsync(Guid userId, string roleName, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .AnyAsync(ur => 
                ur.UserId == userId && 
                ur.Role.Name == roleName && 
                ur.IsActive, 
                cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetUserRoleNamesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.UserRoles
            .Where(ur => ur.UserId == userId && ur.IsActive)
            .Select(ur => ur.Role.Name)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        await _context.UserRoles.AddAsync(userRole, cancellationToken);
    }

    public Task UpdateAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        _context.UserRoles.Update(userRole);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        _context.UserRoles.Remove(userRole);
        return Task.CompletedTask;
    }
}
