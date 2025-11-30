using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TemplateProject.Domain.RefreshTokens;

namespace TemplateProject.Infrastructure.Persistence.ModelConfigurations
{
    internal class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("refresh_tokens");

            builder.HasKey(rt => rt.Id);

            builder.Property(rt => rt.TokenHash)
                .IsRequired();

            builder.Property(rt => rt.ExpiresAt)
                .IsRequired();

            builder.Property(rt => rt.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            builder.Property(rt => rt.Revoked)
                .IsRequired();

            builder.Property(rt => rt.RevokedAt)
                .HasColumnName("revoked_at");

            builder.Property(rt => rt.RevokedReason)
                .HasColumnName("revoked_reason")
                .HasMaxLength(500);

            // Configure DeviceInfo as a complex type
            builder.ComplexProperty(rt => rt.DeviceInfo, deviceInfo =>
            {
                deviceInfo.Property(d => d.DeviceType)
                    .HasColumnName("device_type")
                    .HasMaxLength(50)
                    .IsRequired();

                deviceInfo.Property(d => d.OS)
                    .HasColumnName("os")
                    .HasMaxLength(100)
                    .IsRequired();

                deviceInfo.Property(d => d.Browser)
                    .HasColumnName("browser")
                    .HasMaxLength(100)
                    .IsRequired();

                deviceInfo.Property(d => d.UserAgent)
                    .HasColumnName("user_agent")
                    .HasMaxLength(500)
                    .IsRequired();
            });

            // Configure SessionMetadata as a complex type
            builder.ComplexProperty(rt => rt.SessionMetadata, metadata =>
            {
                metadata.Property(m => m.IPAddress)
                    .HasColumnName("ip_address")
                    .HasMaxLength(45)
                    .IsRequired();

                metadata.Property(m => m.Location)
                    .HasColumnName("location")
                    .HasMaxLength(200);

                metadata.Property(m => m.LastActivity)
                    .HasColumnName("last_activity")
                    .IsRequired();

                metadata.Property(m => m.CreatedAt)
                    .HasColumnName("session_created_at")
                    .IsRequired();
            });
        }
    }
}
