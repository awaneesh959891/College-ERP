using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Domain.SaasPlatform;

namespace CollegeERP.Application.SaasPlatform.Abstractions;

public interface ISaasCommercialService
{
    Task<SubscriptionPlanChangeResultDto> UpgradeOrDowngradePlanAsync(ChangeSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
    Task<SubscriptionInvoiceDto> RenewSubscriptionAsync(RenewSubscriptionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubscriptionInvoiceDto>> GetInvoicesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<SubscriptionInvoiceDto> CreateManualInvoiceAsync(CreateManualInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<SubscriptionInvoiceDto> MarkInvoicePaidAsync(Guid invoiceId, PayInvoiceRequest request, CancellationToken cancellationToken = default);

    Task<TenantMeteringSummaryDto> GetMeteringSummaryAsync(Guid? collegeId, string? periodKey, CancellationToken cancellationToken = default);
    Task<UsageMetricPointDto> RecordUsageMetricAsync(RecordUsageMetricRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantOnboardingTaskDto>> GetOnboardingTasksAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<OnboardingAutomationResultDto> RunOnboardingAutomationAsync(Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantCustomDomainDto>> GetCustomDomainsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TenantCustomDomainDto> AddCustomDomainAsync(AddCustomDomainRequest request, CancellationToken cancellationToken = default);
    Task<TenantCustomDomainDto> VerifyCustomDomainAsync(Guid domainId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task DeleteCustomDomainAsync(Guid domainId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<TenantWhiteLabelProfileDto> GetWhiteLabelProfileAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TenantWhiteLabelProfileDto> UpdateWhiteLabelProfileAsync(UpdateWhiteLabelRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantIntegrationDto>> GetIntegrationsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TenantIntegrationDto> UpsertIntegrationAsync(UpsertTenantIntegrationRequest request, CancellationToken cancellationToken = default);
    Task<TenantIntegrationDto> VerifyIntegrationAsync(Guid integrationId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantWebhookDto>> GetWebhooksAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<CreatedWebhookResponse> CreateWebhookAsync(UpsertWebhookRequest request, CancellationToken cancellationToken = default);
    Task<TenantWebhookDeliveryDto> DispatchWebhookTestAsync(Guid webhookId, DispatchWebhookTestRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantWebhookDeliveryDto>> GetWebhookDeliveriesAsync(Guid webhookId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantApiKeyDto>> GetApiKeysAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<CreatedApiKeyResponse> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken cancellationToken = default);
    Task<TenantApiKeyDto> RevokeApiKeyAsync(Guid apiKeyId, RevokeApiKeyRequest request, CancellationToken cancellationToken = default);
    Task<ApiKeyVerificationResultDto> VerifyApiKeyAsync(VerifyApiKeyRequest request, string? callerIp, CancellationToken cancellationToken = default);
}

public interface ISaasPlatformGovernanceService
{
    Task<MaintenanceStatusDto> GetMaintenanceStatusAsync(CancellationToken cancellationToken = default);
    Task<MaintenanceStatusDto> UpdateMaintenanceStatusAsync(UpdateMaintenanceModeRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlatformAnnouncementDto>> GetAllAnnouncementsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformAnnouncementDto>> GetActiveAnnouncementsForCurrentTenantAsync(CancellationToken cancellationToken = default);
    Task<PlatformAnnouncementDto> CreateAnnouncementAsync(UpsertPlatformAnnouncementRequest request, CancellationToken cancellationToken = default);
    Task<PlatformAnnouncementDto> UpdateAnnouncementAsync(Guid id, UpsertPlatformAnnouncementRequest request, CancellationToken cancellationToken = default);
    Task DeleteAnnouncementAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlatformFeatureFlagDto>> GetFeatureFlagsAsync(CancellationToken cancellationToken = default);
    Task<PlatformFeatureFlagDto> UpsertFeatureFlagAsync(UpsertPlatformFeatureFlagRequest request, CancellationToken cancellationToken = default);
    Task<FeatureFlagEvaluationDto> EvaluateFeatureFlagAsync(string flagKey, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<PlatformAuditDashboardDto> GetPlatformAuditDashboardAsync(Guid? collegeId, string? search, int days = 30, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SaasSupportTicketDto>> GetSupportTicketsAsync(Guid? collegeId, SaasTicketStatus? status, CancellationToken cancellationToken = default);
    Task<SaasSupportTicketDetailDto> GetSupportTicketDetailAsync(Guid ticketId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<SaasSupportTicketDetailDto> CreateSupportTicketAsync(CreateSaasTicketRequest request, CancellationToken cancellationToken = default);
    Task<SaasSupportTicketDetailDto> AddTicketMessageAsync(Guid ticketId, AddTicketMessageRequest request, CancellationToken cancellationToken = default);
    Task<SaasSupportTicketDto> UpdateTicketStatusAsync(Guid ticketId, UpdateTicketStatusRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantOffboardingRequestDto>> GetOffboardingRequestsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TenantOffboardingRequestDto> CreateOffboardingRequestAsync(CreateOffboardingRequest request, CancellationToken cancellationToken = default);
    Task<TenantOffboardingRequestDto> ExecuteOffboardingAsync(Guid requestId, ExecuteOffboardingRequest request, CancellationToken cancellationToken = default);
    Task<TenantOffboardingRequestDto> CancelOffboardingAsync(Guid requestId, ExecuteOffboardingRequest request, CancellationToken cancellationToken = default);
}
