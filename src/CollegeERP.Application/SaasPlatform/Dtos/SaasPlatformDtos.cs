using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Tenancy;

namespace CollegeERP.Application.SaasPlatform.Dtos;

public sealed record ChangeSubscriptionPlanRequest(
    Guid? CollegeId,
    Guid TargetPlanId,
    BillingCycle BillingCycle,
    bool AutoRenew,
    bool GenerateInvoice = true,
    string? Notes = null);

public sealed record RenewSubscriptionRequest(
    Guid? CollegeId,
    bool GenerateInvoice = true,
    string? PaymentReference = null);

public sealed record SubscriptionInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    Guid CollegeId,
    Guid CollegeSubscriptionId,
    Guid SubscriptionPlanId,
    string PlanNameSnapshot,
    BillingCycle BillingCycle,
    SubscriptionInvoiceType InvoiceType,
    SubscriptionInvoiceStatus Status,
    decimal SubtotalAmount,
    decimal ProrationCreditAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    string CurrencyCode,
    DateTimeOffset PeriodStartUtc,
    DateTimeOffset PeriodEndUtc,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset DueAtUtc,
    DateTimeOffset? PaidAtUtc,
    string? PaymentReference,
    string LineItemsJson);

public sealed record SubscriptionPlanChangeResultDto(
    string ChangeType,
    string PreviousPlanCode,
    string NewPlanCode,
    decimal ProrationCreditAmount,
    decimal NewChargeAmount,
    SubscriptionInvoiceDto? Invoice);

public sealed record CreateManualInvoiceRequest(
    Guid? CollegeId,
    string PlanNameSnapshot,
    decimal SubtotalAmount,
    decimal TaxAmount,
    string CurrencyCode,
    string Description);

public sealed record PayInvoiceRequest(
    Guid? CollegeId,
    string PaymentReference);

public sealed record UsageMetricPointDto(
    UsageMetricType MetricType,
    string PeriodKey,
    long TotalQuantity,
    string Unit,
    DateTimeOffset? LastRecordedAtUtc);

public sealed record TenantMeteringSummaryDto(
    Guid CollegeId,
    string CurrentPeriodKey,
    IReadOnlyList<UsageMetricPointDto> CurrentPeriodMetrics,
    IReadOnlyList<UsageMetricPointDto> RecentRecords);

public sealed record RecordUsageMetricRequest(
    Guid? CollegeId,
    UsageMetricType MetricType,
    long Quantity,
    string? Unit,
    string? MetadataJson);

public sealed record TenantOnboardingTaskDto(
    Guid Id,
    string TaskKey,
    string Title,
    string Description,
    int DisplayOrder,
    OnboardingTaskStatus Status,
    DateTimeOffset? CompletedAtUtc,
    string? Notes);

public sealed record OnboardingAutomationResultDto(
    Guid CollegeId,
    int TasksCompleted,
    int TotalTasks,
    IReadOnlyList<TenantOnboardingTaskDto> Tasks);

public sealed record TenantCustomDomainDto(
    Guid Id,
    string DomainName,
    string VerificationMethod,
    string VerificationToken,
    CustomDomainStatus Status,
    bool IsPrimary,
    DateTimeOffset? VerifiedAtUtc,
    DateTimeOffset? SslProvisionedAtUtc,
    DateTimeOffset? LastCheckedAtUtc);

public sealed record AddCustomDomainRequest(
    Guid? CollegeId,
    string DomainName,
    string VerificationMethod,
    bool IsPrimary);

public sealed record TenantWhiteLabelProfileDto(
    Guid Id,
    Guid CollegeId,
    string BrandDisplayName,
    string CustomPortalTitle,
    string? LoginBackgroundUrl,
    string? FaviconUrl,
    bool HidePoweredByBadge,
    string CustomEmailFromName,
    string? CustomSupportUrl,
    string? CustomTermsUrl,
    string? CustomPrivacyUrl,
    string CustomCssVariablesJson);

public sealed record UpdateWhiteLabelRequest(
    Guid? CollegeId,
    string BrandDisplayName,
    string CustomPortalTitle,
    string? LoginBackgroundUrl,
    string? FaviconUrl,
    bool HidePoweredByBadge,
    string CustomEmailFromName,
    string? CustomSupportUrl,
    string? CustomTermsUrl,
    string? CustomPrivacyUrl,
    string CustomCssVariablesJson);

public sealed record TenantIntegrationDto(
    Guid Id,
    string ProviderKey,
    string Category,
    string DisplayName,
    bool IsEnabled,
    string? EndpointUrl,
    string SettingsJson,
    bool HasSecret,
    string? SecretMaskHint,
    DateTimeOffset? LastVerifiedAtUtc);

public sealed record UpsertTenantIntegrationRequest(
    Guid? CollegeId,
    string ProviderKey,
    string Category,
    string DisplayName,
    bool IsEnabled,
    string? EndpointUrl,
    string SettingsJson,
    string? PlaintextSecret);

public sealed record TenantWebhookDto(
    Guid Id,
    string Name,
    string TargetUrl,
    string EventsCsv,
    string SecretPrefix,
    bool IsActive,
    int MaxRetries,
    int ConsecutiveFailures,
    DateTimeOffset? LastTriggeredAtUtc);

public sealed record CreatedWebhookResponse(
    TenantWebhookDto Webhook,
    string PlaintextSigningSecret);

public sealed record UpsertWebhookRequest(
    Guid? CollegeId,
    string Name,
    string TargetUrl,
    string EventsCsv,
    bool IsActive,
    int MaxRetries);

public sealed record DispatchWebhookTestRequest(
    Guid? CollegeId,
    string EventType,
    string PayloadJson);

public sealed record TenantWebhookDeliveryDto(
    Guid Id,
    Guid WebhookSubscriptionId,
    string EventType,
    string SignatureHeader,
    int HttpStatusCode,
    string? ResponseBodySnippet,
    bool Succeeded,
    int AttemptCount,
    long DurationMs,
    DateTimeOffset DeliveredAtUtc);

public sealed record TenantApiKeyDto(
    Guid Id,
    string Name,
    string KeyPrefix,
    string ScopesCsv,
    int RateLimitPerMinute,
    DateTimeOffset? ExpiresAtUtc,
    DateTimeOffset? LastUsedAtUtc,
    string? LastUsedIp,
    bool IsRevoked,
    DateTimeOffset? RevokedAtUtc,
    string? RevokedReason);

public sealed record CreatedApiKeyResponse(
    TenantApiKeyDto ApiKey,
    string RawApiKey);

public sealed record CreateApiKeyRequest(
    Guid? CollegeId,
    string Name,
    string ScopesCsv,
    int RateLimitPerMinute,
    int? ExpiresInDays);

public sealed record RevokeApiKeyRequest(
    Guid? CollegeId,
    string Reason);

public sealed record VerifyApiKeyRequest(
    string RawApiKey,
    string? RequiredScope);

public sealed record ApiKeyVerificationResultDto(
    bool IsValid,
    Guid? TenantId,
    Guid? ApiKeyId,
    string? ScopesCsv,
    int RateLimitPerMinute,
    string Message);

// Governance & Platform Operations
public sealed record MaintenanceStatusDto(
    bool IsEnabled,
    string Title,
    string Message,
    DateTimeOffset? ScheduledStartUtc,
    DateTimeOffset? ScheduledEndUtc,
    bool AllowPlatformAdmins,
    string? AllowedIpAddressesCsv,
    bool IsCurrentlyInMaintenance,
    string UpdatedByEmail,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UpdateMaintenanceModeRequest(
    bool IsEnabled,
    string Title,
    string Message,
    DateTimeOffset? ScheduledStartUtc,
    DateTimeOffset? ScheduledEndUtc,
    bool AllowPlatformAdmins,
    string? AllowedIpAddressesCsv);

public sealed record PlatformAnnouncementDto(
    Guid Id,
    string Title,
    string Message,
    AnnouncementSeverity Severity,
    string? TargetPlanCode,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    bool IsDismissible,
    bool IsActive,
    string? ActionLabel,
    string? ActionUrl);

public sealed record UpsertPlatformAnnouncementRequest(
    string Title,
    string Message,
    AnnouncementSeverity Severity,
    string? TargetPlanCode,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    bool IsDismissible,
    bool IsActive,
    string? ActionLabel,
    string? ActionUrl);

public sealed record PlatformFeatureFlagDto(
    Guid Id,
    string Key,
    string Name,
    string Description,
    string Category,
    bool IsEnabledGlobally,
    int RolloutPercentage,
    string? AllowedPlanCodesCsv,
    string? AllowedTenantIdsCsv,
    string? BlockedTenantIdsCsv);

public sealed record UpsertPlatformFeatureFlagRequest(
    string Key,
    string Name,
    string Description,
    string Category,
    bool IsEnabledGlobally,
    int RolloutPercentage,
    string? AllowedPlanCodesCsv,
    string? AllowedTenantIdsCsv,
    string? BlockedTenantIdsCsv);

public sealed record FeatureFlagEvaluationDto(
    string FlagKey,
    Guid TenantId,
    string? PlanCode,
    bool IsEnabled);

public sealed record TenantOffboardingRequestDto(
    Guid Id,
    Guid CollegeId,
    string CollegeName,
    string Reason,
    string RequestedByEmail,
    OffboardingStatus Status,
    DateTimeOffset ScheduledDeletionUtc,
    Guid? FinalDataExportId,
    bool SubscriptionCancelled,
    bool ApiKeysRevoked,
    bool WebhooksDisabled,
    DateTimeOffset? CompletedAtUtc,
    string? CompletedBy,
    string? Notes);

public sealed record CreateOffboardingRequest(
    Guid? CollegeId,
    string Reason,
    int GracePeriodDays = 14);

public sealed record ExecuteOffboardingRequest(
    string? Notes);

public sealed record SaasSupportTicketDto(
    Guid Id,
    Guid CollegeId,
    string CollegeName,
    string TicketNumber,
    string Subject,
    SaasTicketCategory Category,
    SaasTicketPriority Priority,
    SaasTicketStatus Status,
    string CreatedByEmail,
    string? AssignedToEmail,
    DateTimeOffset SlaDueAtUtc,
    DateTimeOffset? FirstResponseAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record SaasSupportTicketMessageDto(
    Guid Id,
    Guid SupportTicketId,
    string AuthorEmail,
    string AuthorRole,
    string Body,
    bool IsInternalNote,
    DateTimeOffset CreatedAtUtc);

public sealed record SaasSupportTicketDetailDto(
    SaasSupportTicketDto Ticket,
    IReadOnlyList<SaasSupportTicketMessageDto> Messages);

public sealed record CreateSaasTicketRequest(
    Guid? CollegeId,
    string Subject,
    SaasTicketCategory Category,
    SaasTicketPriority Priority,
    string InitialMessage);

public sealed record AddTicketMessageRequest(
    Guid? CollegeId,
    string Body,
    bool IsInternalNote = false);

public sealed record UpdateTicketStatusRequest(
    SaasTicketStatus Status,
    string? AssignedToEmail);

public sealed record AuditSummaryMetricDto(
    string Label,
    long Count);

public sealed record PlatformAuditEventDto(
    Guid Id,
    string Source,
    Guid? TenantId,
    string TenantName,
    string Action,
    string? ResourceType,
    string? ResourceId,
    string ActorEmail,
    bool Succeeded,
    DateTimeOffset OccurredAtUtc,
    string? DetailsJson);

public sealed record PlatformAuditDashboardDto(
    int TotalEventsLast30Days,
    int SecurityAlertsCount,
    int ActiveCollegesCount,
    int OpenSupportTicketsCount,
    IReadOnlyList<AuditSummaryMetricDto> TopActions,
    IReadOnlyList<AuditSummaryMetricDto> EventsByTenant,
    IReadOnlyList<PlatformAuditEventDto> RecentEvents);
