using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Domain.Users.Entities;
using SubmittalTracker.Infrastructure.Persistence.Configurations;
using SubmittalTracker.Infrastructure.Security.Identity.Entities;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Users.Configurations;

public sealed class UserConfiguration : BaseEntityConfiguration<User>
{
    public override void Configure(EntityTypeBuilder<User> builder)
    {
        base.Configure(builder);

        builder.ToTable("Users");

        builder.Property(u => u.Id).HasColumnName("UserId");

        builder.Property(u => u.Email)
            .HasConversion(
                e => e.Value,
                v => Email.Create(v))
            .HasColumnName("Email")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(u => u.DisplayName)
            .HasColumnName("DisplayName")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasColumnName("Role")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(u => u.Status)
            .HasConversion<string>()
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(u => u.DeactivatedAt)
            .HasColumnName("DeactivatedAt")
            .HasColumnType("datetimeoffset(7)")
            .IsRequired(false);

        // UC-03
        builder.HasIndex(u => u.Email).IsUnique();

        // IX-07
        builder.HasIndex(u => new { u.Role, u.Status });

        // CC-08, CC-09, CC-10
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint(
                "CK_Users_Role",
                "[Role] IN ('Submitter','ProjectManager','TechnicalReviewer','SystemAdministrator')");

            tb.HasCheckConstraint(
                "CK_Users_Status",
                "[Status] IN ('Active','Deactivated')");

            tb.HasCheckConstraint(
                "CK_Users_DeactivatedAt",
                "([Status] = 'Active' AND [DeactivatedAt] IS NULL) OR " +
                "([Status] = 'Deactivated' AND [DeactivatedAt] IS NOT NULL)");
        });

        ConfigureRowVersion(builder);
    }
}