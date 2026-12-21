using System.Security.Cryptography;
using System.Text;
using CollegeERP.Domain.Common;
using CollegeERP.Domain.Tenancy;

namespace CollegeERP.Domain.SaasPlatform;

public sealed class SubscriptionInvoice : AuditableEntity<Guid>, ITenantEntity
{
    private SubscriptionInvoice() { }

    public Guid TenantId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public Guid CollegeSubscriptionId { get; private set; }
    public Guid SubscriptionPlanId { get; private set; }
    public string PlanNameSnapshot { get; private set; } = string.Empty;
    public BillingCycle BillingCycle { get; private set; }
    public SubscriptionInvoiceType InvoiceType { get; private set; }
    public SubscriptionInvoiceStatus Status { get; private set; } = SubscriptionInvoiceStatus.Issued;
    public decimal SubtotalAmount { get; private set; }
    public decimal ProrationCreditAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateTimeOffset PeriodStartUtc { get; private set; }
    public DateTimeOffset PeriodEndUtc { get; private set; }
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset DueAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }
    public string? PaymentReference { get; private set; }
    public string LineItemsJson { get; private set; } = "[]";

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static SubscriptionInvoice Create(
        Guid tenantId,
        string invoiceNumber,
        Guid collegeSubscriptionId,
        Guid subscriptionPlanId,
        string planNameSnapshot,
        BillingCycle billingCycle,
        SubscriptionInvoiceType invoiceType,
        decimal subtotalAmount,
        decimal prorationCreditAmount,
        decimal taxAmount,
        string currencyCode,
        DateTimeOffset periodStartUtc,
        DateTimeOffset periodEndUtc,
        DateTimeOffset now,
        DateTimeOffset dueAtUtc,
        string lineItemsJson)
    {
        var subtotal = Math.Max(0m, Math.Round(subtotalAmount, 2, MidpointRounding.AwayFromZero));
        var credit = Math.Max(0m, Math.Round(prorationCreditAmount, 2, MidpointRounding.AwayFromZero));
        var tax = Math.Max(0m, Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero));
        var total = Math.Max(0m, Math.Round(subtotal - credit + tax, 2, MidpointRounding.AwayFromZero));

        return new SubscriptionInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant(),
            CollegeSubscriptionId = collegeSubscriptionId,
            SubscriptionPlanId = subscriptionPlanId,
            PlanNameSnapshot = planNameSnapshot.Trim(),
            BillingCycle = billingCycle,
            InvoiceType = invoiceType,
            Status = SubscriptionInvoiceStatus.Issued,
            SubtotalAmount = subtotal,
            ProrationCreditAmount = credit,
            TaxAmount = tax,
            TotalAmount = total,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
            PeriodStartUtc = periodStartUtc,
            PeriodEndUtc = periodEndUtc,
            IssuedAtUtc = now,
            DueAtUtc = dueAtUtc,
            LineItemsJson = string.IsNullOrWhiteSpace(lineItemsJson) ? "[]" : lineItemsJson.Trim()
        };
    }

    public void MarkPaid(string paymentReference, DateTimeOffset now)
    {
        if (Status == SubscriptionInvoiceStatus.Voided)
        {
            throw new InvalidOperationException("Voided invoices cannot be marked paid.");
        }

        Status = SubscriptionInvoiceStatus.Paid;
        PaidAtUtc = now;
        PaymentReference = paymentReference.Trim();
    }

    public void Void()
    {
        if (Status == SubscriptionInvoiceStatus.Paid)
        {
            throw new InvalidOperationException("Paid invoices cannot be voided.");
        }

        Status = SubscriptionInvoiceStatus.Voided;
    }
}

public sealed class TenantUsageMetricRecord : AuditableEntity<Guid>, ITenantEntity
{
    private TenantUsageMetricRecord() { }

    public Guid TenantId { get; private set; }
    public UsageMetricType MetricType { get; private set; }
    public string PeriodKey { get; private set; } = string.Empty;
    public long Quantity { get; private set; }
    public string Unit { get; private set; } = "count";
    public string RecordedBy { get; private set; } = string.Empty;
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string? MetadataJson { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantUsageMetricRecord Create(
        Guid tenantId,
        UsageMetricType metricType,
        string periodKey,
        long quantity,
        string unit,
        string recordedBy,
        DateTimeOffset now,
        string? metadataJson = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        MetricType = metricType,
        PeriodKey = periodKey.Trim(),
        Quantity = Math.Max(0, quantity),
        Unit = string.IsNullOrWhiteSpace(unit) ? "count" : unit.Trim(),
        RecordedBy = string.IsNullOrWhiteSpace(recordedBy) ? "system" : recordedBy.Trim(),
        RecordedAtUtc = now,
        MetadataJson = string.IsNullOrWhiteSpace(metadataJson) ? null : metadataJson.Trim()
    };
}

public sealed class TenantOnboardingTask : AuditableEntity<Guid>, ITenantEntity
{
    private TenantOnboardingTask() { }

    public Guid TenantId { get; private set; }
    public string TaskKey { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; }
    public OnboardingTaskStatus Status { get; private set; } = OnboardingTaskStatus.Pending;
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantOnboardingTask Create(
        Guid tenantId,
        string taskKey,
        string title,
        string description,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TaskKey = taskKey.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Description = description.Trim(),
        DisplayOrder = Math.Max(0, displayOrder),
        Status = OnboardingTaskStatus.Pending
    };

    public void MarkCompleted(DateTimeOffset now, string? notes = null)
    {
        Status = OnboardingTaskStatus.Completed;
        CompletedAtUtc ??= now;
        if (!string.IsNullOrWhiteSpace(notes)) Notes = notes.Trim();
    }

    public void MarkFailed(string reason)
    {
        Status = OnboardingTaskStatus.Failed;
        Notes = reason.Trim();
    }
}

public sealed class TenantCustomDomain : AuditableEntity<Guid>, ITenantEntity
{
    private TenantCustomDomain() { }

    public Guid TenantId { get; private set; }
    public string DomainName { get; private set; } = string.Empty;
    public string VerificationMethod { get; private set; } = "DNS_TXT";
    public string VerificationToken { get; private set; } = string.Empty;
    public CustomDomainStatus Status { get; private set; } = CustomDomainStatus.PendingVerification;
    public bool IsPrimary { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public DateTimeOffset? SslProvisionedAtUtc { get; private set; }
    public DateTimeOffset? LastCheckedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantCustomDomain Create(
        Guid tenantId,
        string domainName,
        string verificationMethod,
        string verificationToken,
        bool isPrimary) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DomainName = domainName.Trim().ToLowerInvariant(),
        VerificationMethod = string.IsNullOrWhiteSpace(verificationMethod) ? "DNS_TXT" : verificationMethod.Trim().ToUpperInvariant(),
        VerificationToken = verificationToken.Trim(),
        Status = CustomDomainStatus.PendingVerification,
        IsPrimary = isPrimary
    };

    public void MarkVerifiedAndActivateSsl(DateTimeOffset now)
    {
        LastCheckedAtUtc = now;
        VerifiedAtUtc ??= now;
        SslProvisionedAtUtc ??= now;
        Status = CustomDomainStatus.SslActive;
    }

    public void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;
}

public sealed class TenantWhiteLabelProfile : AuditableEntity<Guid>, ITenantEntity
{
    private TenantWhiteLabelProfile() { }

    public Guid TenantId { get; private set; }
    public string BrandDisplayName { get; private set; } = string.Empty;
    public string CustomPortalTitle { get; private set; } = string.Empty;
    public string? LoginBackgroundUrl { get; private set; }
    public string? FaviconUrl { get; private set; }
    public bool HidePoweredByBadge { get; private set; }
    public string CustomEmailFromName { get; private set; } = string.Empty;
    public string? CustomSupportUrl { get; private set; }
    public string? CustomTermsUrl { get; private set; }
    public string? CustomPrivacyUrl { get; private set; }
    public string CustomCssVariablesJson { get; private set; } = "{}";

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantWhiteLabelProfile CreateDefault(Guid tenantId, string collegeName) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        BrandDisplayName = collegeName.Trim(),
        CustomPortalTitle = $"{collegeName.Trim()} Portal",
        CustomEmailFromName = collegeName.Trim(),
        CustomCssVariablesJson = "{}"
    };

    public void Update(
        string brandDisplayName,
        string customPortalTitle,
        string? loginBackgroundUrl,
        string? faviconUrl,
        bool hidePoweredByBadge,
        string customEmailFromName,
        string? customSupportUrl,
        string? customTermsUrl,
        string? customPrivacyUrl,
        string customCssVariablesJson)
    {
        BrandDisplayName = brandDisplayName.Trim();
        CustomPortalTitle = customPortalTitle.Trim();
        LoginBackgroundUrl = TrimOrNull(loginBackgroundUrl);
        FaviconUrl = TrimOrNull(faviconUrl);
        HidePoweredByBadge = hidePoweredByBadge;
        CustomEmailFromName = customEmailFromName.Trim();
        CustomSupportUrl = TrimOrNull(customSupportUrl);
        CustomTermsUrl = TrimOrNull(customTermsUrl);
        CustomPrivacyUrl = TrimOrNull(customPrivacyUrl);
        CustomCssVariablesJson = string.IsNullOrWhiteSpace(customCssVariablesJson) ? "{}" : customCssVariablesJson.Trim();
    }

    private static string? TrimOrNull(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

public sealed class TenantOffboardingRequest : AuditableEntity<Guid>, ITenantEntity
{
    private TenantOffboardingRequest() { }

    public Guid TenantId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string RequestedByEmail { get; private set; } = string.Empty;
    public OffboardingStatus Status { get; private set; } = OffboardingStatus.Requested;
    public DateTimeOffset ScheduledDeletionUtc { get; private set; }
    public Guid? FinalDataExportId { get; private set; }
    public bool SubscriptionCancelled { get; private set; }
    public bool ApiKeysRevoked { get; private set; }
    public bool WebhooksDisabled { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? CompletedBy { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantOffboardingRequest Create(
        Guid tenantId,
        string reason,
        string requestedByEmail,
        DateTimeOffset scheduledDeletionUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Reason = reason.Trim(),
        RequestedByEmail = requestedByEmail.Trim().ToLowerInvariant(),
        Status = OffboardingStatus.Requested,
        ScheduledDeletionUtc = scheduledDeletionUtc
    };

    public void MarkCompleted(
        Guid? exportId,
        bool subscriptionCancelled,
        bool apiKeysRevoked,
        bool webhooksDisabled,
        string completedBy,
        DateTimeOffset now,
        string? notes)
    {
        Status = OffboardingStatus.Deactivated;
        FinalDataExportId = exportId;
        SubscriptionCancelled = subscriptionCancelled;
        ApiKeysRevoked = apiKeysRevoked;
        WebhooksDisabled = webhooksDisabled;
        CompletedAtUtc = now;
        CompletedBy = completedBy.Trim();
        if (!string.IsNullOrWhiteSpace(notes)) Notes = notes.Trim();
    }

    public void Cancel(string actor, string? notes)
    {
        if (Status == OffboardingStatus.Deactivated || Status == OffboardingStatus.DataPurged)
        {
            throw new InvalidOperationException("Already executed offboarding requests cannot be cancelled.");
        }

        Status = OffboardingStatus.Cancelled;
        CompletedBy = actor.Trim();
        if (!string.IsNullOrWhiteSpace(notes)) Notes = notes.Trim();
    }
}

public sealed class SaasSupportTicket : AuditableEntity<Guid>, ITenantEntity
{
    private SaasSupportTicket() { }

    public Guid TenantId { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public SaasTicketCategory Category { get; private set; }
    public SaasTicketPriority Priority { get; private set; } = SaasTicketPriority.Normal;
    public SaasTicketStatus Status { get; private set; } = SaasTicketStatus.Open;
    public string CreatedByEmail { get; private set; } = string.Empty;
    public string? AssignedToEmail { get; private set; }
    public DateTimeOffset SlaDueAtUtc { get; private set; }
    public DateTimeOffset? FirstResponseAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static SaasSupportTicket Create(
        Guid tenantId,
        string ticketNumber,
        string subject,
        SaasTicketCategory category,
        SaasTicketPriority priority,
        string createdByEmail,
        DateTimeOffset now)
    {
        var slaHours = priority switch
        {
            SaasTicketPriority.Urgent => 4,
            SaasTicketPriority.High => 12,
            SaasTicketPriority.Normal => 24,
            _ => 48
        };

        return new SaasSupportTicket
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TicketNumber = ticketNumber.Trim().ToUpperInvariant(),
            Subject = subject.Trim(),
            Category = category,
            Priority = priority,
            Status = SaasTicketStatus.Open,
            CreatedByEmail = createdByEmail.Trim().ToLowerInvariant(),
            SlaDueAtUtc = now.AddHours(slaHours)
        };
    }

    public void RecordStaffReply(DateTimeOffset now) => FirstResponseAtUtc ??= now;

    public void UpdateStatus(SaasTicketStatus status, string? assignedToEmail, DateTimeOffset now)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(assignedToEmail))
        {
            AssignedToEmail = assignedToEmail.Trim().ToLowerInvariant();
        }
        if (status is SaasTicketStatus.Resolved or SaasTicketStatus.Closed)
        {
            ResolvedAtUtc ??= now;
        }
    }
}

public sealed class SaasSupportTicketMessage : AuditableEntity<Guid>, ITenantEntity
{
    private SaasSupportTicketMessage() { }

    public Guid TenantId { get; private set; }
    public Guid SupportTicketId { get; private set; }
    public string AuthorEmail { get; private set; } = string.Empty;
    public string AuthorRole { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public bool IsInternalNote { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static SaasSupportTicketMessage Create(
        Guid tenantId,
        Guid supportTicketId,
        string authorEmail,
        string authorRole,
        string body,
        bool isInternalNote) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SupportTicketId = supportTicketId,
        AuthorEmail = authorEmail.Trim().ToLowerInvariant(),
        AuthorRole = authorRole.Trim(),
        Body = body.Trim(),
        IsInternalNote = isInternalNote
    };
}

public sealed class PlatformAnnouncement : AuditableEntity<Guid>
{
    private PlatformAnnouncement() { }

    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public AnnouncementSeverity Severity { get; private set; } = AnnouncementSeverity.Info;
    public string? TargetPlanCode { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset? EndsAtUtc { get; private set; }
    public bool IsDismissible { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public string? ActionLabel { get; private set; }
    public string? ActionUrl { get; private set; }

    public static PlatformAnnouncement Create(
        string title,
        string message,
        AnnouncementSeverity severity,
        string? targetPlanCode,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc,
        bool isDismissible,
        bool isActive,
        string? actionLabel,
        string? actionUrl) => new()
    {
        Id = Guid.NewGuid(),
        Title = title.Trim(),
        Message = message.Trim(),
        Severity = severity,
        TargetPlanCode = string.IsNullOrWhiteSpace(targetPlanCode) ? null : targetPlanCode.Trim().ToUpperInvariant(),
        StartsAtUtc = startsAtUtc,
        EndsAtUtc = endsAtUtc,
        IsDismissible = isDismissible,
        IsActive = isActive,
        ActionLabel = string.IsNullOrWhiteSpace(actionLabel) ? null : actionLabel.Trim(),
        ActionUrl = string.IsNullOrWhiteSpace(actionUrl) ? null : actionUrl.Trim()
    };

    public void Update(
        string title,
        string message,
        AnnouncementSeverity severity,
        string? targetPlanCode,
        DateTimeOffset startsAtUtc,
        DateTimeOffset? endsAtUtc,
        bool isDismissible,
        bool isActive,
        string? actionLabel,
        string? actionUrl)
    {
        Title = title.Trim();
        Message = message.Trim();
        Severity = severity;
        TargetPlanCode = string.IsNullOrWhiteSpace(targetPlanCode) ? null : targetPlanCode.Trim().ToUpperInvariant();
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        IsDismissible = isDismissible;
        IsActive = isActive;
        ActionLabel = string.IsNullOrWhiteSpace(actionLabel) ? null : actionLabel.Trim();
        ActionUrl = string.IsNullOrWhiteSpace(actionUrl) ? null : actionUrl.Trim();
    }

    public bool IsCurrentlyActive(DateTimeOffset now, string? tenantPlanCode = null)
    {
        if (!IsActive || StartsAtUtc > now || (EndsAtUtc.HasValue && EndsAtUtc.Value < now))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(TargetPlanCode)
            || string.Equals(TargetPlanCode, tenantPlanCode, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class PlatformFeatureFlag : AuditableEntity<Guid>
{
    private PlatformFeatureFlag() { }

    public string Key { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Experience";
    public bool IsEnabledGlobally { get; private set; }
    public int RolloutPercentage { get; private set; } = 100;
    public string? AllowedPlanCodesCsv { get; private set; }
    public string? AllowedTenantIdsCsv { get; private set; }
    public string? BlockedTenantIdsCsv { get; private set; }

    public static PlatformFeatureFlag Create(
        string key,
        string name,
        string description,
        string category,
        bool isEnabledGlobally,
        int rolloutPercentage,
        string? allowedPlanCodesCsv,
        string? allowedTenantIdsCsv,
        string? blockedTenantIdsCsv) => new()
    {
        Id = Guid.NewGuid(),
        Key = key.Trim().ToLowerInvariant(),
        Name = name.Trim(),
        Description = description.Trim(),
        Category = string.IsNullOrWhiteSpace(category) ? "Experience" : category.Trim(),
        IsEnabledGlobally = isEnabledGlobally,
        RolloutPercentage = Math.Clamp(rolloutPercentage, 0, 100),
        AllowedPlanCodesCsv = CleanCsv(allowedPlanCodesCsv),
        AllowedTenantIdsCsv = CleanCsv(allowedTenantIdsCsv),
        BlockedTenantIdsCsv = CleanCsv(blockedTenantIdsCsv)
    };

    public void Update(
        string name,
        string description,
        string category,
        bool isEnabledGlobally,
        int rolloutPercentage,
        string? allowedPlanCodesCsv,
        string? allowedTenantIdsCsv,
        string? blockedTenantIdsCsv)
    {
        Name = name.Trim();
        Description = description.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? "Experience" : category.Trim();
        IsEnabledGlobally = isEnabledGlobally;
        RolloutPercentage = Math.Clamp(rolloutPercentage, 0, 100);
        AllowedPlanCodesCsv = CleanCsv(allowedPlanCodesCsv);
        AllowedTenantIdsCsv = CleanCsv(allowedTenantIdsCsv);
        BlockedTenantIdsCsv = CleanCsv(blockedTenantIdsCsv);
    }

    public bool EvaluateForTenant(Guid tenantId, string? planCode)
    {
        if (ContainsToken(BlockedTenantIdsCsv, tenantId.ToString()))
        {
            return false;
        }

        if (ContainsToken(AllowedTenantIdsCsv, tenantId.ToString()))
        {
            return true;
        }

        if (!IsEnabledGlobally)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(AllowedPlanCodesCsv)
            && !ContainsToken(AllowedPlanCodesCsv, planCode ?? string.Empty))
        {
            return false;
        }

        if (RolloutPercentage >= 100) return true;
        if (RolloutPercentage <= 0) return false;

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{Key}:{tenantId:D}"));
        var bucket = BitConverter.ToUInt32(bytes, 0) % 100;
        return bucket < (uint)RolloutPercentage;
    }

    private static bool ContainsToken(string? csv, string target)
        => !string.IsNullOrWhiteSpace(csv)
           && !string.IsNullOrWhiteSpace(target)
           && csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Contains(target.Trim(), StringComparer.OrdinalIgnoreCase);

    private static string? CleanCsv(string? raw)
        => string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
}

public sealed class PlatformMaintenanceConfiguration : AuditableEntity<Guid>
{
    private PlatformMaintenanceConfiguration() { }

    public bool IsEnabled { get; private set; }
    public string Title { get; private set; } = "Scheduled Platform Maintenance";
    public string Message { get; private set; } = "Platform maintenance is currently in progress. Please try again shortly.";
    public DateTimeOffset? ScheduledStartUtc { get; private set; }
    public DateTimeOffset? ScheduledEndUtc { get; private set; }
    public bool AllowPlatformAdmins { get; private set; } = true;
    public string? AllowedIpAddressesCsv { get; private set; }
    public string UpdatedByEmail { get; private set; } = "system";

    public static PlatformMaintenanceConfiguration CreateDefault() => new()
    {
        Id = Guid.NewGuid(),
        IsEnabled = false,
        AllowPlatformAdmins = true
    };

    public void Update(
        bool isEnabled,
        string title,
        string message,
        DateTimeOffset? scheduledStartUtc,
        DateTimeOffset? scheduledEndUtc,
        bool allowPlatformAdmins,
        string? allowedIpAddressesCsv,
        string updatedByEmail)
    {
        IsEnabled = isEnabled;
        Title = string.IsNullOrWhiteSpace(title) ? "Scheduled Platform Maintenance" : title.Trim();
        Message = string.IsNullOrWhiteSpace(message)
            ? "Platform maintenance is currently in progress. Please try again shortly."
            : message.Trim();
        ScheduledStartUtc = scheduledStartUtc;
        ScheduledEndUtc = scheduledEndUtc;
        AllowPlatformAdmins = allowPlatformAdmins;
        AllowedIpAddressesCsv = string.IsNullOrWhiteSpace(allowedIpAddressesCsv) ? null : allowedIpAddressesCsv.Trim();
        UpdatedByEmail = updatedByEmail.Trim();
    }

    public bool IsActiveAt(DateTimeOffset now)
    {
        if (!IsEnabled) return false;
        if (ScheduledStartUtc.HasValue && ScheduledStartUtc.Value > now) return false;
        if (ScheduledEndUtc.HasValue && ScheduledEndUtc.Value < now) return false;
        return true;
    }
}

public sealed class TenantIntegrationConfig : AuditableEntity<Guid>, ITenantEntity
{
    private TenantIntegrationConfig() { }

    public Guid TenantId { get; private set; }
    public string ProviderKey { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; } = true;
    public string? EndpointUrl { get; private set; }
    public string SettingsJson { get; private set; } = "{}";
    public string? ProtectedSecret { get; private set; }
    public string? SecretMaskHint { get; private set; }
    public DateTimeOffset? LastVerifiedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantIntegrationConfig Create(
        Guid tenantId,
        string providerKey,
        string category,
        string displayName,
        bool isEnabled,
        string? endpointUrl,
        string settingsJson,
        string? protectedSecret,
        string? secretMaskHint) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ProviderKey = providerKey.Trim().ToLowerInvariant(),
        Category = category.Trim(),
        DisplayName = displayName.Trim(),
        IsEnabled = isEnabled,
        EndpointUrl = string.IsNullOrWhiteSpace(endpointUrl) ? null : endpointUrl.Trim(),
        SettingsJson = string.IsNullOrWhiteSpace(settingsJson) ? "{}" : settingsJson.Trim(),
        ProtectedSecret = protectedSecret,
        SecretMaskHint = secretMaskHint
    };

    public void Update(
        string category,
        string displayName,
        bool isEnabled,
        string? endpointUrl,
        string settingsJson,
        string? protectedSecret,
        string? secretMaskHint)
    {
        Category = category.Trim();
        DisplayName = displayName.Trim();
        IsEnabled = isEnabled;
        EndpointUrl = string.IsNullOrWhiteSpace(endpointUrl) ? null : endpointUrl.Trim();
        SettingsJson = string.IsNullOrWhiteSpace(settingsJson) ? "{}" : settingsJson.Trim();
        if (!string.IsNullOrWhiteSpace(protectedSecret))
        {
            ProtectedSecret = protectedSecret;
            SecretMaskHint = secretMaskHint;
        }
    }

    public void MarkVerified(DateTimeOffset now) => LastVerifiedAtUtc = now;
}

public sealed class TenantWebhookSubscription : AuditableEntity<Guid>, ITenantEntity
{
    private TenantWebhookSubscription() { }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string TargetUrl { get; private set; } = string.Empty;
    public string EventsCsv { get; private set; } = "*";
    public string ProtectedSigningSecret { get; private set; } = string.Empty;
    public string SecretPrefix { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public int MaxRetries { get; private set; } = 3;
    public int ConsecutiveFailures { get; private set; }
    public DateTimeOffset? LastTriggeredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantWebhookSubscription Create(
        Guid tenantId,
        string name,
        string targetUrl,
        string eventsCsv,
        string protectedSigningSecret,
        string secretPrefix,
        bool isActive,
        int maxRetries) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Name = name.Trim(),
        TargetUrl = targetUrl.Trim(),
        EventsCsv = string.IsNullOrWhiteSpace(eventsCsv) ? "*" : eventsCsv.Trim(),
        ProtectedSigningSecret = protectedSigningSecret,
        SecretPrefix = secretPrefix,
        IsActive = isActive,
        MaxRetries = Math.Clamp(maxRetries, 1, 10)
    };

    public void Update(string name, string targetUrl, string eventsCsv, bool isActive, int maxRetries)
    {
        Name = name.Trim();
        TargetUrl = targetUrl.Trim();
        EventsCsv = string.IsNullOrWhiteSpace(eventsCsv) ? "*" : eventsCsv.Trim();
        IsActive = isActive;
        MaxRetries = Math.Clamp(maxRetries, 1, 10);
    }

    public void Disable() => IsActive = false;

    public void RecordDeliveryOutcome(bool succeeded, DateTimeOffset now)
    {
        LastTriggeredAtUtc = now;
        ConsecutiveFailures = succeeded ? 0 : ConsecutiveFailures + 1;
    }
}

public sealed class TenantWebhookDeliveryLog : AuditableEntity<Guid>, ITenantEntity
{
    private TenantWebhookDeliveryLog() { }

    public Guid TenantId { get; private set; }
    public Guid WebhookSubscriptionId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = "{}";
    public string SignatureHeader { get; private set; } = string.Empty;
    public int HttpStatusCode { get; private set; }
    public string? ResponseBodySnippet { get; private set; }
    public bool Succeeded { get; private set; }
    public int AttemptCount { get; private set; } = 1;
    public long DurationMs { get; private set; }
    public DateTimeOffset DeliveredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantWebhookDeliveryLog Create(
        Guid tenantId,
        Guid webhookSubscriptionId,
        string eventType,
        string payloadJson,
        string signatureHeader,
        int httpStatusCode,
        string? responseBodySnippet,
        bool succeeded,
        int attemptCount,
        long durationMs,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        WebhookSubscriptionId = webhookSubscriptionId,
        EventType = eventType.Trim(),
        PayloadJson = payloadJson,
        SignatureHeader = signatureHeader,
        HttpStatusCode = httpStatusCode,
        ResponseBodySnippet = responseBodySnippet,
        Succeeded = succeeded,
        AttemptCount = Math.Max(1, attemptCount),
        DurationMs = Math.Max(0, durationMs),
        DeliveredAtUtc = now
    };
}

public sealed class TenantApiKey : AuditableEntity<Guid>, ITenantEntity
{
    private TenantApiKey() { }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string KeyPrefix { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string ScopesCsv { get; private set; } = string.Empty;
    public int RateLimitPerMinute { get; private set; } = 120;
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public DateTimeOffset? LastUsedAtUtc { get; private set; }
    public string? LastUsedIp { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokedReason { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantApiKey Create(
        Guid tenantId,
        string name,
        string keyPrefix,
        string keyHash,
        string scopesCsv,
        int rateLimitPerMinute,
        DateTimeOffset? expiresAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Name = name.Trim(),
        KeyPrefix = keyPrefix.Trim(),
        KeyHash = keyHash.Trim(),
        ScopesCsv = scopesCsv.Trim(),
        RateLimitPerMinute = Math.Clamp(rateLimitPerMinute, 10, 10000),
        ExpiresAtUtc = expiresAtUtc,
        IsRevoked = false
    };

    public bool IsUsable(DateTimeOffset now)
        => !IsRevoked && (!ExpiresAtUtc.HasValue || ExpiresAtUtc.Value > now);

    public void RecordUsage(DateTimeOffset now, string? ipAddress)
    {
        LastUsedAtUtc = now;
        LastUsedIp = ipAddress;
    }

    public void Revoke(string reason, DateTimeOffset now)
    {
        IsRevoked = true;
        RevokedAtUtc = now;
        RevokedReason = string.IsNullOrWhiteSpace(reason) ? "Revoked by administrator" : reason.Trim();
    }
}
