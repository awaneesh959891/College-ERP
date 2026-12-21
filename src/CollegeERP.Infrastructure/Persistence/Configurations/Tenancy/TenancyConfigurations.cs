using CollegeERP.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Tenancy;

public sealed class CollegeConfiguration : IEntityTypeConfiguration<College>
{
    public void Configure(EntityTypeBuilder<College> builder)
    {
        builder.ToTable("Colleges", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(24);
        builder.Property(x => x.Slug).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(160);
        builder.Property(x => x.ShortName).HasMaxLength(40);
        builder.Property(x => x.AffiliationNumber).HasMaxLength(80);
        builder.Property(x => x.AccreditationGrade).HasMaxLength(40);
        builder.Property(x => x.WebsiteUrl).HasMaxLength(256);

        builder.Property(x => x.PrimaryContactName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.PrimaryEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.SupportEmail).HasMaxLength(256);
        builder.Property(x => x.PhoneNumber).HasMaxLength(32);
        builder.Property(x => x.AddressLine1).HasMaxLength(200);
        builder.Property(x => x.AddressLine2).HasMaxLength(200);
        builder.Property(x => x.City).HasMaxLength(80);
        builder.Property(x => x.State).HasMaxLength(80);
        builder.Property(x => x.Country).HasMaxLength(80);
        builder.Property(x => x.PostalCode).HasMaxLength(24);

        builder.Property(x => x.PrimaryColor).IsRequired().HasMaxLength(16);
        builder.Property(x => x.SecondaryColor).IsRequired().HasMaxLength(16);
        builder.Property(x => x.AccentColor).IsRequired().HasMaxLength(16);
        builder.Property(x => x.ThemeMode).IsRequired().HasMaxLength(16);
        builder.Property(x => x.CustomDomain).HasMaxLength(128);
        builder.Property(x => x.CustomCssNotes).HasMaxLength(500);
        builder.Property(x => x.LogoStorageKey).HasMaxLength(260);
        builder.Property(x => x.LogoFileName).HasMaxLength(160);
        builder.Property(x => x.LogoContentType).HasMaxLength(80);

        builder.Property(x => x.AcademicYearStartMonth).IsRequired().HasMaxLength(24);
        builder.Property(x => x.CurrentAcademicYear).IsRequired().HasMaxLength(24);
        builder.Property(x => x.MinimumAttendancePercentage).HasPrecision(5, 2);
        builder.Property(x => x.TimeZone).IsRequired().HasMaxLength(64);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.Locale).IsRequired().HasMaxLength(16);

        builder.Property(x => x.ApprovedBy).HasMaxLength(128);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.SuspensionReason).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("IX_Colleges_Code");
        builder.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("IX_Colleges_Slug");
        builder.HasIndex(x => x.Status).HasDatabaseName("IX_Colleges_Status");
    }
}

public sealed class CampusConfiguration : IEntityTypeConfiguration<CollegeERP.Domain.Tenancy.Campus>
{
    public void Configure(EntityTypeBuilder<CollegeERP.Domain.Tenancy.Campus> builder)
    {
        builder.ToTable("Campuses", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(24);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(140);
        builder.Property(x => x.AddressLine1).HasMaxLength(200);
        builder.Property(x => x.City).HasMaxLength(80);
        builder.Property(x => x.State).HasMaxLength(80);
        builder.Property(x => x.Country).HasMaxLength(80);
        builder.Property(x => x.PostalCode).HasMaxLength(24);
        builder.Property(x => x.PhoneNumber).HasMaxLength(32);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<College>()
            .WithMany()
            .HasForeignKey(x => x.CollegeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasDatabaseName("IX_Campuses_TenantId_Code");
    }
}

public sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("SubscriptionPlans", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(24);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(400);
        builder.Property(x => x.MonthlyPrice).HasPrecision(12, 2);
        builder.Property(x => x.AnnualPrice).HasPrecision(12, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.FeaturesJson).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("IX_SubscriptionPlans_Code");
    }
}

public sealed class CollegeSubscriptionConfiguration : IEntityTypeConfiguration<CollegeSubscription>
{
    public void Configure(EntityTypeBuilder<CollegeSubscription> builder)
    {
        builder.ToTable("CollegeSubscriptions", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UnitPriceSnapshot).HasPrecision(12, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(8);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<College>()
            .WithMany()
            .HasForeignKey(x => x.CollegeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<SubscriptionPlan>()
            .WithMany()
            .HasForeignKey(x => x.SubscriptionPlanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("IX_CollegeSubscriptions_TenantId_Status");
    }
}

public sealed class CollegeFeatureOverrideConfiguration : IEntityTypeConfiguration<CollegeFeatureOverride>
{
    public void Configure(EntityTypeBuilder<CollegeFeatureOverride> builder)
    {
        builder.ToTable("CollegeFeatureOverrides", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FeatureKey).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Reason).HasMaxLength(300);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<College>()
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.FeatureKey })
            .IsUnique()
            .HasDatabaseName("IX_CollegeFeatureOverrides_TenantId_FeatureKey");
    }
}

public sealed class CollegeSettingConfiguration : IEntityTypeConfiguration<CollegeSetting>
{
    public void Configure(EntityTypeBuilder<CollegeSetting> builder)
    {
        builder.ToTable("CollegeSettings", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Category).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Key).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Value).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.ValueType).IsRequired().HasMaxLength(24);
        builder.Property(x => x.Description).HasMaxLength(400);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<College>()
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.Category, x.Key })
            .IsUnique()
            .HasDatabaseName("IX_CollegeSettings_TenantId_Category_Key");
    }
}

public sealed class TenantDataExportRequestConfiguration : IEntityTypeConfiguration<TenantDataExportRequest>
{
    public void Configure(EntityTypeBuilder<TenantDataExportRequest> builder)
    {
        builder.ToTable("TenantDataExportRequests", "tenancy");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestedByEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.Format).IsRequired().HasMaxLength(24);
        builder.Property(x => x.IncludeSectionsCsv).IsRequired().HasMaxLength(256);
        builder.Property(x => x.StorageKey).HasMaxLength(300);
        builder.Property(x => x.FileName).HasMaxLength(180);
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.Property(x => x.CreatedBy).HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasOne<College>()
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TenantId, x.CreatedAtUtc })
            .HasDatabaseName("IX_TenantDataExportRequests_TenantId_CreatedAtUtc");
    }
}
