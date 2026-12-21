using CollegeERP.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.Notifications;

internal sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ToTable("Templates", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.SubjectTemplate).HasMaxLength(300).IsRequired();
        builder.Property(x => x.BodyTemplate).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Locale).HasMaxLength(16).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code, x.Channel }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class TenantChannelConfigurationEntityConfig : IEntityTypeConfiguration<TenantChannelConfiguration>
{
    public void Configure(EntityTypeBuilder<TenantChannelConfiguration> builder)
    {
        builder.ToTable("ChannelConfigurations", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProviderName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.SenderIdentifier).HasMaxLength(160);
        builder.HasIndex(x => new { x.TenantId, x.Channel }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class UserNotificationPreferenceConfiguration : IEntityTypeConfiguration<UserNotificationPreference>
{
    public void Configure(EntityTypeBuilder<UserNotificationPreference> builder)
    {
        builder.ToTable("UserPreferences", "notifications");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.UserId, x.EventType }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class NotificationMessageConfiguration : IEntityTypeConfiguration<NotificationMessage>
{
    public void Configure(EntityTypeBuilder<NotificationMessage> builder)
    {
        builder.ToTable("Messages", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RecipientAddress).HasMaxLength(256).IsRequired();
        builder.Property(x => x.RecipientName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.ActionUrl).HasMaxLength(300);
        builder.Property(x => x.ProviderMessageId).HasMaxLength(128);
        builder.Property(x => x.LastError).HasMaxLength(1500);
        builder.HasIndex(x => new { x.TenantId, x.Status, x.ScheduledForUtc, x.NextRetryAtUtc });
        builder.HasIndex(x => new { x.TenantId, x.RecipientUserId, x.Channel, x.ReadAtUtc });
        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey });
    }
}

internal sealed class NotificationDeadLetterConfiguration : IEntityTypeConfiguration<NotificationDeadLetter>
{
    public void Configure(EntityTypeBuilder<NotificationDeadLetter> builder)
    {
        builder.ToTable("DeadLetters", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.FailureReason).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.RequeuedBy).HasMaxLength(256);
        builder.HasOne<NotificationMessage>()
            .WithMany()
            .HasForeignKey(x => x.NotificationMessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NotificationIdempotencyRecordConfiguration : IEntityTypeConfiguration<NotificationIdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<NotificationIdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
    }
}

internal sealed class ScheduledAutomationJobConfiguration : IEntityTypeConfiguration<ScheduledAutomationJob>
{
    public void Configure(EntityTypeBuilder<ScheduledAutomationJob> builder)
    {
        builder.ToTable("ScheduledAutomationJobs", "notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.JobKey).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.TargetChannelsCsv).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CronOrIntervalLabel).HasMaxLength(64).IsRequired();
        builder.Property(x => x.LastRunSummary).HasMaxLength(500);
        builder.Property(x => x.TemplateCode).HasMaxLength(64);
        builder.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.JobKey }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}
