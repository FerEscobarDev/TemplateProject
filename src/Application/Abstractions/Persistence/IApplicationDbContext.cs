using Microsoft.EntityFrameworkCore;
using TemplateProject.Domain.RefreshTokens;
using TemplateProject.Domain.Users;
using TemplateProject.Domain.Users.Entities;

namespace TemplateProject.Application.Abstractions.Persistence
{
    public interface IApplicationDbContext
    {
        DbSet<User> Users { get; }
        DbSet<RefreshToken> RefreshTokens { get; }
        DbSet<ExternalIdentity> ExternalIdentities { get; }
    }
}
