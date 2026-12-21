import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { BillingCycle } from '@core/saas/saas.models';
import {
  AnnouncementSeverity,
  CreatedApiKeyResponse,
  CreatedWebhookResponse,
  FeatureFlagEvaluationDto,
  MaintenanceStatusDto,
  OnboardingAutomationResultDto,
  PlatformAnnouncementDto,
  PlatformAuditDashboardDto,
  PlatformFeatureFlagDto,
  SaasSupportTicketDetailDto,
  SaasSupportTicketDto,
  SaasTicketCategory,
  SaasTicketPriority,
  SaasTicketStatus,
  SubscriptionInvoiceDto,
  SubscriptionPlanChangeResultDto,
  TenantApiKeyDto,
  TenantCustomDomainDto,
  TenantIntegrationDto,
  TenantMeteringSummaryDto,
  TenantOffboardingRequestDto,
  TenantOnboardingTaskDto,
  TenantWebhookDeliveryDto,
  TenantWebhookDto,
  TenantWhiteLabelProfileDto,
  UsageMetricPointDto,
  UsageMetricType
} from './saas-platform.models';

@Injectable({ providedIn: 'root' })
export class SaasPlatformApiService {
  private readonly http = inject(HttpClient);
  private readonly platformBase = `${environment.apiBaseUrl}/saas/platform`;
  private readonly commercialBase = `${environment.apiBaseUrl}/saas/commercial`;

  // Commercial & Tenant SaaS APIs
  changePlan(payload: {
    collegeId?: string | null;
    targetPlanId: string;
    billingCycle: BillingCycle;
    autoRenew: boolean;
    generateInvoice?: boolean;
    notes?: string | null;
  }): Observable<SubscriptionPlanChangeResultDto> {
    return this.http.post<SubscriptionPlanChangeResultDto>(`${this.commercialBase}/subscription/change-plan`, payload);
  }

  renewSubscription(payload: {
    collegeId?: string | null;
    generateInvoice?: boolean;
    paymentReference?: string | null;
  }): Observable<SubscriptionInvoiceDto> {
    return this.http.post<SubscriptionInvoiceDto>(`${this.commercialBase}/subscription/renew`, payload);
  }

  getInvoices(collegeId?: string | null): Observable<SubscriptionInvoiceDto[]> {
    return this.http.get<SubscriptionInvoiceDto[]>(`${this.commercialBase}/invoices`, { params: this.buildParams({ collegeId }) });
  }

  markInvoicePaid(invoiceId: string, collegeId: string | null | undefined, paymentReference: string): Observable<SubscriptionInvoiceDto> {
    return this.http.post<SubscriptionInvoiceDto>(`${this.commercialBase}/invoices/${invoiceId}/pay`, { collegeId, paymentReference });
  }

  getMetering(collegeId?: string | null, periodKey?: string | null): Observable<TenantMeteringSummaryDto> {
    return this.http.get<TenantMeteringSummaryDto>(`${this.commercialBase}/metering`, { params: this.buildParams({ collegeId, periodKey }) });
  }

  recordUsageMetric(payload: {
    collegeId?: string | null;
    metricType: UsageMetricType;
    quantity: number;
    unit?: string | null;
  }): Observable<UsageMetricPointDto> {
    return this.http.post<UsageMetricPointDto>(`${this.commercialBase}/metering/record`, payload);
  }

  getOnboardingTasks(collegeId?: string | null): Observable<TenantOnboardingTaskDto[]> {
    return this.http.get<TenantOnboardingTaskDto[]>(`${this.commercialBase}/onboarding/tasks`, { params: this.buildParams({ collegeId }) });
  }

  automateOnboarding(collegeId?: string | null): Observable<OnboardingAutomationResultDto> {
    return this.http.post<OnboardingAutomationResultDto>(`${this.commercialBase}/onboarding/automate`, {}, { params: this.buildParams({ collegeId }) });
  }

  getDomains(collegeId?: string | null): Observable<TenantCustomDomainDto[]> {
    return this.http.get<TenantCustomDomainDto[]>(`${this.commercialBase}/domains`, { params: this.buildParams({ collegeId }) });
  }

  addDomain(payload: { collegeId?: string | null; domainName: string; verificationMethod: string; isPrimary: boolean }): Observable<TenantCustomDomainDto> {
    return this.http.post<TenantCustomDomainDto>(`${this.commercialBase}/domains`, payload);
  }

  verifyDomain(domainId: string, collegeId?: string | null): Observable<TenantCustomDomainDto> {
    return this.http.post<TenantCustomDomainDto>(`${this.commercialBase}/domains/${domainId}/verify`, {}, { params: this.buildParams({ collegeId }) });
  }

  deleteDomain(domainId: string, collegeId?: string | null): Observable<void> {
    return this.http.delete<void>(`${this.commercialBase}/domains/${domainId}`, { params: this.buildParams({ collegeId }) });
  }

  getWhiteLabel(collegeId?: string | null): Observable<TenantWhiteLabelProfileDto> {
    return this.http.get<TenantWhiteLabelProfileDto>(`${this.commercialBase}/white-label`, { params: this.buildParams({ collegeId }) });
  }

  updateWhiteLabel(payload: {
    collegeId?: string | null;
    brandDisplayName: string;
    customPortalTitle: string;
    loginBackgroundUrl?: string | null;
    faviconUrl?: string | null;
    hidePoweredByBadge: boolean;
    customEmailFromName: string;
    customSupportUrl?: string | null;
    customTermsUrl?: string | null;
    customPrivacyUrl?: string | null;
    customCssVariablesJson: string;
  }): Observable<TenantWhiteLabelProfileDto> {
    return this.http.put<TenantWhiteLabelProfileDto>(`${this.commercialBase}/white-label`, payload);
  }

  getIntegrations(collegeId?: string | null): Observable<TenantIntegrationDto[]> {
    return this.http.get<TenantIntegrationDto[]>(`${this.commercialBase}/integrations`, { params: this.buildParams({ collegeId }) });
  }

  upsertIntegration(payload: {
    collegeId?: string | null;
    providerKey: string;
    category: string;
    displayName: string;
    isEnabled: boolean;
    endpointUrl?: string | null;
    settingsJson: string;
    plaintextSecret?: string | null;
  }): Observable<TenantIntegrationDto> {
    return this.http.put<TenantIntegrationDto>(`${this.commercialBase}/integrations`, payload);
  }

  verifyIntegration(integrationId: string, collegeId?: string | null): Observable<TenantIntegrationDto> {
    return this.http.post<TenantIntegrationDto>(`${this.commercialBase}/integrations/${integrationId}/verify`, {}, { params: this.buildParams({ collegeId }) });
  }

  getWebhooks(collegeId?: string | null): Observable<TenantWebhookDto[]> {
    return this.http.get<TenantWebhookDto[]>(`${this.commercialBase}/webhooks`, { params: this.buildParams({ collegeId }) });
  }

  createWebhook(payload: {
    collegeId?: string | null;
    name: string;
    targetUrl: string;
    eventsCsv: string;
    isActive: boolean;
    maxRetries: number;
  }): Observable<CreatedWebhookResponse> {
    return this.http.post<CreatedWebhookResponse>(`${this.commercialBase}/webhooks`, payload);
  }

  dispatchWebhookTest(webhookId: string, payload: { collegeId?: string | null; eventType: string; payloadJson: string }): Observable<TenantWebhookDeliveryDto> {
    return this.http.post<TenantWebhookDeliveryDto>(`${this.commercialBase}/webhooks/${webhookId}/test`, payload);
  }

  getWebhookDeliveries(webhookId: string, collegeId?: string | null): Observable<TenantWebhookDeliveryDto[]> {
    return this.http.get<TenantWebhookDeliveryDto[]>(`${this.commercialBase}/webhooks/${webhookId}/deliveries`, { params: this.buildParams({ collegeId }) });
  }

  getApiKeys(collegeId?: string | null): Observable<TenantApiKeyDto[]> {
    return this.http.get<TenantApiKeyDto[]>(`${this.commercialBase}/api-keys`, { params: this.buildParams({ collegeId }) });
  }

  createApiKey(payload: {
    collegeId?: string | null;
    name: string;
    scopesCsv: string;
    rateLimitPerMinute: number;
    expiresInDays?: number | null;
  }): Observable<CreatedApiKeyResponse> {
    return this.http.post<CreatedApiKeyResponse>(`${this.commercialBase}/api-keys`, payload);
  }

  revokeApiKey(apiKeyId: string, collegeId: string | null | undefined, reason: string): Observable<TenantApiKeyDto> {
    return this.http.post<TenantApiKeyDto>(`${this.commercialBase}/api-keys/${apiKeyId}/revoke`, { collegeId, reason });
  }

  // Platform Governance & Operations APIs
  getMaintenanceStatus(): Observable<MaintenanceStatusDto> {
    return this.http.get<MaintenanceStatusDto>(`${this.platformBase}/maintenance`);
  }

  updateMaintenanceStatus(payload: {
    isEnabled: boolean;
    title: string;
    message: string;
    scheduledStartUtc?: string | null;
    scheduledEndUtc?: string | null;
    allowPlatformAdmins: boolean;
    allowedIpAddressesCsv?: string | null;
  }): Observable<MaintenanceStatusDto> {
    return this.http.put<MaintenanceStatusDto>(`${this.platformBase}/maintenance`, payload);
  }

  getAllAnnouncements(): Observable<PlatformAnnouncementDto[]> {
    return this.http.get<PlatformAnnouncementDto[]>(`${this.platformBase}/announcements`);
  }

  getActiveAnnouncements(): Observable<PlatformAnnouncementDto[]> {
    return this.http.get<PlatformAnnouncementDto[]>(`${this.platformBase}/announcements/active`);
  }

  createAnnouncement(payload: {
    title: string;
    message: string;
    severity: AnnouncementSeverity;
    targetPlanCode?: string | null;
    startsAtUtc: string;
    endsAtUtc?: string | null;
    isDismissible: boolean;
    isActive: boolean;
    actionLabel?: string | null;
    actionUrl?: string | null;
  }): Observable<PlatformAnnouncementDto> {
    return this.http.post<PlatformAnnouncementDto>(`${this.platformBase}/announcements`, payload);
  }

  deleteAnnouncement(id: string): Observable<void> {
    return this.http.delete<void>(`${this.platformBase}/announcements/${id}`);
  }

  getFeatureFlags(): Observable<PlatformFeatureFlagDto[]> {
    return this.http.get<PlatformFeatureFlagDto[]>(`${this.platformBase}/feature-flags`);
  }

  upsertFeatureFlag(payload: {
    key: string;
    name: string;
    description: string;
    category: string;
    isEnabledGlobally: boolean;
    rolloutPercentage: number;
    allowedPlanCodesCsv?: string | null;
    allowedTenantIdsCsv?: string | null;
    blockedTenantIdsCsv?: string | null;
  }): Observable<PlatformFeatureFlagDto> {
    return this.http.put<PlatformFeatureFlagDto>(`${this.platformBase}/feature-flags`, payload);
  }

  evaluateFeatureFlag(flagKey: string, collegeId?: string | null): Observable<FeatureFlagEvaluationDto> {
    return this.http.get<FeatureFlagEvaluationDto>(`${this.platformBase}/feature-flags/${encodeURIComponent(flagKey)}/evaluate`, {
      params: this.buildParams({ collegeId })
    });
  }

  getAuditDashboard(collegeId?: string | null, search?: string | null, days = 30): Observable<PlatformAuditDashboardDto> {
    return this.http.get<PlatformAuditDashboardDto>(`${this.platformBase}/audit-dashboard`, {
      params: this.buildParams({ collegeId, search, days: String(days) })
    });
  }

  getSupportTickets(collegeId?: string | null, status?: SaasTicketStatus | null): Observable<SaasSupportTicketDto[]> {
    return this.http.get<SaasSupportTicketDto[]>(`${this.platformBase}/tickets`, { params: this.buildParams({ collegeId, status }) });
  }

  getSupportTicketDetail(ticketId: string, collegeId?: string | null): Observable<SaasSupportTicketDetailDto> {
    return this.http.get<SaasSupportTicketDetailDto>(`${this.platformBase}/tickets/${ticketId}`, { params: this.buildParams({ collegeId }) });
  }

  createSupportTicket(payload: {
    collegeId?: string | null;
    subject: string;
    category: SaasTicketCategory;
    priority: SaasTicketPriority;
    initialMessage: string;
  }): Observable<SaasSupportTicketDetailDto> {
    return this.http.post<SaasSupportTicketDetailDto>(`${this.platformBase}/tickets`, payload);
  }

  addTicketMessage(ticketId: string, payload: { collegeId?: string | null; body: string; isInternalNote?: boolean }): Observable<SaasSupportTicketDetailDto> {
    return this.http.post<SaasSupportTicketDetailDto>(`${this.platformBase}/tickets/${ticketId}/messages`, payload);
  }

  updateTicketStatus(ticketId: string, payload: { status: SaasTicketStatus; assignedToEmail?: string | null }): Observable<SaasSupportTicketDto> {
    return this.http.put<SaasSupportTicketDto>(`${this.platformBase}/tickets/${ticketId}/status`, payload);
  }

  getOffboardingRequests(collegeId?: string | null): Observable<TenantOffboardingRequestDto[]> {
    return this.http.get<TenantOffboardingRequestDto[]>(`${this.platformBase}/offboarding`, { params: this.buildParams({ collegeId }) });
  }

  createOffboardingRequest(payload: { collegeId?: string | null; reason: string; gracePeriodDays: number }): Observable<TenantOffboardingRequestDto> {
    return this.http.post<TenantOffboardingRequestDto>(`${this.platformBase}/offboarding`, payload);
  }

  executeOffboarding(requestId: string, notes?: string | null): Observable<TenantOffboardingRequestDto> {
    return this.http.post<TenantOffboardingRequestDto>(`${this.platformBase}/offboarding/${requestId}/execute`, { notes });
  }

  private buildParams(values: Record<string, string | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(values)) {
      if (v) {
        params = params.set(k, v);
      }
    }
    return params;
  }
}
