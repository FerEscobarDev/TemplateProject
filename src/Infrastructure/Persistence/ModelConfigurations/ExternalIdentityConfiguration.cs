using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TemplateProject.Domain.Users.Entities;
using TemplateProject.Domain.Users.ValueObjects;

namespace TemplateProject.Infrastructure.Persistence.ModelConfigurations;

/// <summary>
/// Entity Framework configuration for ExternalIdentity entity.
/// </summary>
internal sealed class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentity>
{
    public void Configure(EntityTypeBuilder<ExternalIdentity> builder)
    {
        builder.ToTable("external_identities");

        builder.HasKey(ei => ei.Id);

        builder.Property(ei => ei.Id)
            .HasColumnName("id")
            .ValueGeneratedNever(); // Guid is generated in the domain

        builder.Property(ei => ei.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        // Configure ExternalProvider as owned entity (complex type)
        builder.OwnsOne(ei => ei.Provider, providerBuilder =>
        {
            providerBuilder.Property(p => p.ProviderName)
                .HasColumnName("provider_name")
                .HasMaxLength(50)
                .IsRequired();

            providerBuilder.Property(p => p.ProviderId)
                .HasColumnName("provider_id")
                .HasMaxLength(256)
                .IsRequired();

            providerBuilder.Property(p => p.DisplayName)
                .HasColumnName("provider_display_name")
                .HasMaxLength(100)
                .IsRequired();
        });

        builder.Property(ei => ei.ExternalEmail)
            .HasColumnName("external_email")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(ei => ei.ExternalName)
            .HasColumnName("external_name")
            .HasMaxLength(200);

        builder.Property(ei => ei.LinkedAt)
            .HasColumnName("linked_at")
            .IsRequired();

        builder.Property(ei => ei.LastUsedAt)
            .HasColumnName("last_used_at")
            .IsRequired();

        builder.Property(ei => ei.UnlinkedAt)
            .HasColumnName("unlinked_at");

        builder.Property(ei => ei.IsActive)
            .HasColumnName("is_active")
            .IsRequired();

        // Indexes for performance
        builder.HasIndex(ei => ei.UserId)
            .HasDatabaseName("ix_external_identities_user_id");

        // Index for active external identities
        builder.HasIndex(ei => new { ei.UserId, ei.IsActive })
            .HasDatabaseName("ix_external_identities_user_id_is_active");

        // Configure the relationship with User (if not already configured)
        // The User entity should have a navigation property for ExternalIdentities
        builder.HasOne<Domain.Users.User>()
            .WithMany(u => u.ExternalIdentities)
            .HasForeignKey(ei => ei.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
