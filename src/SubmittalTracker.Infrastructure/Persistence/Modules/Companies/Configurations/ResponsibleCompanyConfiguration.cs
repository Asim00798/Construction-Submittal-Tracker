using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SubmittalTracker.Domain.Companies.Entities;
using SubmittalTracker.Domain.Shared.ValueObjects;
using SubmittalTracker.Infrastructure.Persistence.Configurations;

namespace SubmittalTracker.Infrastructure.Persistence.Modules.Companies.Configurations;

public sealed class ResponsibleCompanyConfiguration : BaseEntityConfiguration<ResponsibleCompany>
{
    public override void Configure(EntityTypeBuilder<ResponsibleCompany> builder)
    {
        base.Configure(builder);

        builder.ToTable("ResponsibleCompanies");

        builder.Property(c => c.Id).HasColumnName("CompanyId");

        builder.Property(c => c.Name)
            .HasColumnName("Name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Type)
            .HasConversion<string>()
            .HasColumnName("Type")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasColumnName("Status")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(c => c.Notes)
            .HasColumnName("Notes")
            .HasMaxLength(1000)
            .IsRequired(false);

        // CompanyContact VO: three nullable columns.
        // Email is nullable on the VO; the conversion must pass null through
        // rather than dereferencing it (CompanyContact permits name-only or
        // phone-only contacts).
        builder.OwnsOne(c => c.Contact, cb =>
        {
            cb.Property(cc => cc.Name)
                .HasColumnName("ContactName")
                .HasMaxLength(100)
                .IsRequired(false);

            cb.Property(cc => cc.PhoneNumber)
                .HasColumnName("ContactPhone")
                .HasMaxLength(50)
                .IsRequired(false);

            cb.Property(cc => cc.Email)
                .HasConversion(
                    e => e == null ? null : e.Value,
                    v => v == null ? null : Email.Create(v))
                .HasColumnName("ContactEmail")
                .HasMaxLength(254)
                .IsRequired(false);
        });

        builder.Navigation(c => c.Contact).IsRequired(false);

        // IX-05
        builder.HasIndex(c => c.Status).IncludeProperties(c => c.Name);

        // CC-06, CC-07
        builder.ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_ResponsibleCompanies_Type",
                "[Type] IN ('GeneralContractor','Subcontractor','Supplier','Consultant','Other')");

            tb.HasCheckConstraint("CK_ResponsibleCompanies_Status",
                "[Status] IN ('Active','Archived')");
        });

        ConfigureRowVersion(builder);
    }
}