using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TemplateProject.Domain.Users;

namespace TemplateProject.Infrastructure.Persistence.ModelConfigurations
{
    internal class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users");

            builder.HasKey(u => u.Id);

            // Configure Email Value Object
            builder.OwnsOne(u => u.Email, email =>
            {
                email.Property(e => e.Value)
                    .HasColumnName("email")
                    .IsRequired()
                    .HasMaxLength(256);

                email.HasIndex(e => e.Value).IsUnique();
            });

            // Configure UserName Value Object
            builder.OwnsOne(u => u.UserName, userName =>
            {
                userName.Property(un => un.Value)
                    .HasColumnName("user_name")
                    .IsRequired()
                    .HasMaxLength(30);

                userName.HasIndex(un => un.Value).IsUnique();
            });

            // Configure PersonName Value Object
            builder.OwnsOne(u => u.PersonName, personName =>
            {
                personName.Property(pn => pn.FirstName)
                    .HasColumnName("first_name")
                    .IsRequired()
                    .HasMaxLength(50);

                personName.Property(pn => pn.LastName)
                    .HasColumnName("last_name")
                    .IsRequired()
                    .HasMaxLength(50);
            });

            builder.Property(u => u.PasswordHash)
                .IsRequired();

            builder.HasMany(u => u.RefreshTokens)
                   .WithOne(rt => rt.User)
                   .HasForeignKey(rt => rt.UserId);

            // Ignore compatibility properties
            builder.Ignore(u => u.FirstName);
            builder.Ignore(u => u.LastName);
        }
    }
}
