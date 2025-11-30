using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TemplateProject.Domain.Users.Entities;

namespace TemplateProject.Infrastructure.Persistence.ModelConfigurations;

/// <summary>
/// Entity Framework configuration for the UserRole entity.
/// Defines the database schema and relationships for user role assignments.
/// </summary>
internal class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");

        builder.HasKey(ur => ur.Id);

        builder.Property(ur => ur.Id)
            .IsRequired();

        builder.Property(ur => ur.UserId)
            .IsRequired();

        builder.Property(ur => ur.AssignedBy)
            .IsRequired();

        builder.Property(ur => ur.AssignedAt)
            .IsRequired();

        builder.Property(ur => ur.RevokedAt)
            .IsRequired(false);

        builder.Property(ur => ur.RevokedBy)
            .IsRequired(false);

        builder.Property(ur => ur.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Configure Role Value Object
        builder.OwnsOne(ur => ur.Role, role =>
        {
            role.Property(r => r.Name)
                .HasColumnName("role_name")
                .IsRequired()
                .HasMaxLength(50);

            role.Property(r => r.Description)
                .HasColumnName("role_description")
                .IsRequired()
                .HasMaxLength(200);

            role.Property(r => r.IsSystemRole)
                .HasColumnName("is_system_role")
                .IsRequired()
                .HasDefaultValue(false);
        });

        // Basic indexes for efficient queries
        builder.HasIndex(ur => ur.UserId)
            .HasDatabaseName("ix_user_roles_user_id");

        builder.HasIndex(ur => ur.IsActive)
            .HasDatabaseName("ix_user_roles_is_active");

        builder.HasIndex(ur => new { ur.UserId, ur.IsActive })
            .HasDatabaseName("ix_user_roles_user_id_is_active");

        // Audit trail indexes
        builder.HasIndex(ur => ur.AssignedBy)
            .HasDatabaseName("ix_user_roles_assigned_by");

        builder.HasIndex(ur => ur.RevokedBy)
            .HasDatabaseName("ix_user_roles_revoked_by")
            .HasFilter("revoked_by IS NOT NULL");

        // Note: Complex indexes involving value object properties will be created via migration
        // as raw SQL due to EF Core design-time limitations
    }
}
