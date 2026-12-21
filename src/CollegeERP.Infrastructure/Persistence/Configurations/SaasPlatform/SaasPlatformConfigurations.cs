using CollegeERP.Domain.SaasPlatform;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.SaasPlatform;

internal sealed class SubscriptionInvoiceConfiguration : IEntityTypeConfiguration<SubscriptionInvoice>
{
    public void Configure(EntityTypeBuilder<SubscriptionInvoice> builder)
    {
        builder.ToTable("SubscriptionInvoices", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.PlanNameSnapshot).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(x => x.PaymentReference).HasMaxLength(120);
        builder.Property(x => x.LineItemsJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.SubtotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.ProrationCreditAmount).HasPrecision(18, 2);
        builder.Property(x => x.TaxAmount).HasPrecision(18, 2);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.HasIndex(x => x.InvoiceNumber).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.IssuedAtUtc });
    }
}

internal sealed class TenantUsageMetricRecordConfiguration : IEntityTypeConfiguration<TenantUsageMetricRecord>
{
    public void Configure(EntityTypeBuilder<TenantUsageMetricRecord> builder)
    {
        builder.ToTable("TenantUsageMetrics", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PeriodKey).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Unit).HasMaxLength(32).IsRequired();
        builder.Property(x => x.RecordedBy).HasMaxLength(200).IsRequired();
        builder.Property(x => x.MetadataJson).HasMaxLength(2000);
        builder.HasIndex(x => new { x.TenantId, x.PeriodKey, x.MetricType, x.RecordedAtUtc });
    }
}

internal sealed class TenantOnboardingTaskConfiguration : IEntityTypeConfiguration<TenantOnboardingTask>
{
    public void Configure(EntityTypeBuilder<TenantOnboardingTask> builder)
    {
        builder.ToTable("TenantOnboardingTasks", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TaskKey).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasIndex(x => new { x.TenantId, x.TaskKey }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class TenantCustomDomainConfiguration : IEntityTypeConfiguration<TenantCustomDomain>
{
    public void Configure(EntityTypeBuilder<TenantCustomDomain> builder)
    {
        builder.ToTable("TenantCustomDomains", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DomainName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.VerificationMethod).HasMaxLength(32).IsRequired();
        builder.Property(x => x.VerificationToken).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => x.DomainName).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.IsPrimary });
    }
}

internal sealed class TenantWhiteLabelProfileConfiguration : IEntityTypeConfiguration<TenantWhiteLabelProfile>
{
    public void Configure(EntityTypeBuilder<TenantWhiteLabelProfile> builder)
    {
        builder.ToTable("TenantWhiteLabelProfiles", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BrandDisplayName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CustomPortalTitle).HasMaxLength(140).IsRequired();
        builder.Property(x => x.LoginBackgroundUrl).HasMaxLength(500);
        builder.Property(x => x.FaviconUrl).HasMaxLength(500);
        builder.Property(x => x.CustomEmailFromName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CustomSupportUrl).HasMaxLength(500);
        builder.Property(x => x.CustomTermsUrl).HasMaxLength(500);
        builder.Property(x => x.CustomPrivacyUrl).HasMaxLength(500);
        builder.Property(x => x.CustomCssVariablesJson).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => x.TenantId).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class TenantOffboardingRequestConfiguration : IEntityTypeConfiguration<TenantOffboardingRequest>
{
    public void Configure(EntityTypeBuilder<TenantOffboardingRequest> builder)
    {
        builder.ToTable("TenantOffboardingRequests", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.RequestedByEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.CompletedBy).HasMaxLength(256);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc });
    }
}

internal sealed class SaasSupportTicketConfiguration : IEntityTypeConfiguration<SaasSupportTicket>
{
    public void Configure(EntityTypeBuilder<SaasSupportTicket> builder)
    {
        builder.ToTable("SaasSupportTickets", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TicketNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CreatedByEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.AssignedToEmail).HasMaxLength(256);
        builder.HasIndex(x => x.TicketNumber).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAtUtc });
    }
}

internal sealed class SaasSupportTicketMessageConfiguration : IEntityTypeConfiguration<SaasSupportTicketMessage>
{
    public void Configure(EntityTypeBuilder<SaasSupportTicketMessage> builder)
    {
        builder.ToTable("SaasSupportTicketMessages", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AuthorEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.AuthorRole).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.SupportTicketId, x.CreatedAtUtc });
        builder.HasOne<SaasSupportTicket>()
            .WithMany()
            .HasForeignKey(x => x.SupportTicketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PlatformAnnouncementConfiguration : IEntityTypeConfiguration<PlatformAnnouncement>
{
    public void Configure(EntityTypeBuilder<PlatformAnnouncement> builder)
    {
        builder.ToTable("PlatformAnnouncements", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1500).IsRequired();
        builder.Property(x => x.TargetPlanCode).HasMaxLength(64);
        builder.Property(x => x.ActionLabel).HasMaxLength(80);
        builder.Property(x => x.ActionUrl).HasMaxLength(500);
        builder.HasIndex(x => new { x.IsActive, x.StartsAtUtc });
    }
}

internal sealed class PlatformFeatureFlagConfiguration : IEntityTypeConfiguration<PlatformFeatureFlag>
{
    public void Configure(EntityTypeBuilder<PlatformFeatureFlag> builder)
    {
        builder.ToTable("PlatformFeatureFlags", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Key).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(400).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(64).IsRequired();
        builder.Property(x => x.AllowedPlanCodesCsv).HasMaxLength(500);
        builder.Property(x => x.AllowedTenantIdsCsv).HasMaxLength(2000);
        builder.Property(x => x.BlockedTenantIdsCsv).HasMaxLength(2000);
        builder.HasIndex(x => x.Key).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class PlatformMaintenanceConfigurationEntityConfiguration : IEntityTypeConfiguration<PlatformMaintenanceConfiguration>
{
    public void Configure(EntityTypeBuilder<PlatformMaintenanceConfiguration> builder)
    {
        builder.ToTable("PlatformMaintenanceConfigurations", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(1200).IsRequired();
        builder.Property(x => x.AllowedIpAddressesCsv).HasMaxLength(1000);
        builder.Property(x => x.UpdatedByEmail).HasMaxLength(256).IsRequired();
    }
}

internal sealed class TenantIntegrationConfigConfiguration : IEntityTypeConfiguration<TenantIntegrationConfig>
{
    public void Configure(EntityTypeBuilder<TenantIntegrationConfig> builder)
    {
        builder.ToTable("TenantIntegrationConfigs", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProviderKey).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.EndpointUrl).HasMaxLength(500);
        builder.Property(x => x.SettingsJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.ProtectedSecret).HasMaxLength(4000);
        builder.Property(x => x.SecretMaskHint).HasMaxLength(32);
        builder.HasIndex(x => new { x.TenantId, x.ProviderKey }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class TenantWebhookSubscriptionConfiguration : IEntityTypeConfiguration<TenantWebhookSubscription>
{
    public void Configure(EntityTypeBuilder<TenantWebhookSubscription> builder)
    {
        builder.ToTable("TenantWebhookSubscriptions", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.TargetUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EventsCsv).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ProtectedSigningSecret).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.SecretPrefix).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.IsActive });
    }
}

internal sealed class TenantWebhookDeliveryLogConfiguration : IEntityTypeConfiguration<TenantWebhookDeliveryLog>
{
    public void Configure(EntityTypeBuilder<TenantWebhookDeliveryLog> builder)
    {
        builder.ToTable("TenantWebhookDeliveryLogs", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EventType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.PayloadJson).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.SignatureHeader).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ResponseBodySnippet).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TenantId, x.WebhookSubscriptionId, x.DeliveredAtUtc });
        builder.HasOne<TenantWebhookSubscription>()
            .WithMany()
            .HasForeignKey(x => x.WebhookSubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TenantApiKeyConfiguration : IEntityTypeConfiguration<TenantApiKey>
{
    public void Configure(EntityTypeBuilder<TenantApiKey> builder)
    {
        builder.ToTable("TenantApiKeys", "saas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.KeyPrefix).HasMaxLength(32).IsRequired();
        builder.Property(x => x.KeyHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ScopesCsv).HasMaxLength(400).IsRequired();
        builder.Property(x => x.LastUsedIp).HasMaxLength(64);
        builder.Property(x => x.RevokedReason).HasMaxLength(300);
        builder.HasIndex(x => x.KeyHash).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => new { x.TenantId, x.IsRevoked });
    }
}
