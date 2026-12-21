using CollegeERP.Domain.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Reporting;

internal sealed class ReportExecutionRecordConfiguration : IEntityTypeConfiguration<ReportExecutionRecord>
{
    public void Configure(EntityTypeBuilder<ReportExecutionRecord> builder)
    {
        builder.ToTable("ReportExecutions", "reporting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReportCode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FiltersJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.SummaryJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(300);
        builder.Property(x => x.FileName).HasMaxLength(200);
        builder.Property(x => x.ContentType).HasMaxLength(120);
        builder.Property(x => x.RequestedByEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(1500);
        builder.Property(x => x.LastDownloadedBy).HasMaxLength(256);

        builder.HasIndex(x => new { x.TenantId, x.ReportCode })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc });
    }
}

internal sealed class ReportDownloadLogConfiguration : IEntityTypeConfiguration<ReportDownloadLog>
{
    public void Configure(EntityTypeBuilder<ReportDownloadLog> builder)
    {
        builder.ToTable("ReportDownloadLogs", "reporting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReportCode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DownloadedByEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.IpAddress).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(300);

        builder.HasIndex(x => new { x.TenantId, x.ReportExecutionRecordId, x.DownloadedAtUtc });

        builder.HasOne<ReportExecutionRecord>()
            .WithMany()
            .HasForeignKey(x => x.ReportExecutionRecordId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ScheduledReportDefinitionConfiguration : IEntityTypeConfiguration<ScheduledReportDefinition>
{
    public void Configure(EntityTypeBuilder<ScheduledReportDefinition> builder)
    {
        builder.ToTable("ScheduledReports", "reporting");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.ScheduleLabel).HasMaxLength(80).IsRequired();
        builder.Property(x => x.FiltersJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.RecipientsCsv).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.CreatedByEmail).HasMaxLength(256).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
