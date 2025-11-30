using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TemplateProject.Domain.Users.Entities;

namespace TemplateProject.Infrastructure.Persistence.ModelConfigurations;

/// <summary>
/// Entity Framework configuration for the UserPermission entity.
/// Defines the database schema and relationships for user permission grants.
/// </summary>
internal class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> builder)
    {
        builder.ToTable("user_permissions");

        builder.HasKey(up => up.Id);

        builder.Property(up => up.Id)
            .IsRequired();

        builder.Property(up => up.UserId)
            .IsRequired();

        builder.Property(up => up.GrantedBy)
            .IsRequired();

        builder.Property(up => up.GrantedAt)
            .IsRequired();

        builder.Property(up => up.RevokedAt)
            .IsRequired(false);

        builder.Property(up => up.RevokedBy)
            .IsRequired(false);

        builder.Property(up => up.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Configure Permission Value Object
        builder.OwnsOne(up => up.Permission, permission =>
        {
            permission.Property(p => p.Name)
                .HasColumnName("permission_name")
                .IsRequired()
                .HasMaxLength(100);

            permission.Property(p => p.Category)
                .HasColumnName("permission_category")
                .IsRequired()
                .HasMaxLength(50);

            permission.Property(p => p.Description)
                .HasColumnName("permission_description")
                .IsRequired()
                .HasMaxLength(300);

            // Index for efficient permission queries
            permission.HasIndex(p => p.Name)
                .HasDatabaseName("ix_user_permissions_permission_name");

            permission.HasIndex(p => p.Category)
                .HasDatabaseName("ix_user_permissions_permission_category");
        });

        // Indexes for efficient queries
        builder.HasIndex(up => up.UserId)
            .HasDatabaseName("ix_user_permissions_user_id");

        builder.HasIndex(up => up.IsActive)
            .HasDatabaseName("ix_user_permissions_is_active");

        builder.HasIndex(up => new { up.UserId, up.IsActive })
            .HasDatabaseName("ix_user_permissions_user_id_is_active");

        // Audit trail indexes
        builder.HasIndex(up => up.GrantedBy)
            .HasDatabaseName("ix_user_permissions_granted_by");

        builder.HasIndex(up => up.RevokedBy)
            .HasDatabaseName("ix_user_permissions_revoked_by")
            .HasFilter("revoked_by IS NOT NULL");

        // Note: Complex composite indexes with value object properties will be created via raw SQL in migrations
        // due to EF Core limitations with complex expressions in HasIndex
    }
}
