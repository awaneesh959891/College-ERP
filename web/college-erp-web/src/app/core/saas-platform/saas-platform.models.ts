import { BillingCycle } from '@core/saas/saas.models';

export type SubscriptionInvoiceType = 'Initial' | 'Renewal' | 'UpgradeProration' | 'Manual';
export type SubscriptionInvoiceStatus = 'Draft' | 'Issued' | 'Paid' | 'PastDue' | 'Voided';
export type UsageMetricType =
  | 'ApiCalls'
  | 'WebhookDeliveries'
  | 'StorageMb'
  | 'EmailsSent'
  | 'ReportExports'
  | 'ActiveStudents'
  | 'ActiveUsers';
export type OnboardingTaskStatus = 'Pending' | 'Completed' | 'Skipped' | 'Failed';
export type CustomDomainStatus = 'PendingVerification' | 'Verified' | 'SslActive' | 'Failed';
export type OffboardingStatus = 'Requested' | 'ExportingData' | 'GracePeriod' | 'Deactivated' | 'DataPurged' | 'Cancelled';
export type SaasTicketCategory = 'Billing' | 'Technical' | 'CustomDomain' | 'DataExport' | 'Onboarding' | 'FeatureRequest' | 'Security';
export type SaasTicketPriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type SaasTicketStatus = 'Open' | 'InProgress' | 'WaitingOnTenant' | 'Resolved' | 'Closed';
export type AnnouncementSeverity = 'Info' | 'Warning' | 'Critical' | 'Release';

export interface SubscriptionInvoiceDto {
  id: string;
  invoiceNumber: string;
  collegeId: string;
  collegeSubscriptionId: string;
  subscriptionPlanId: string;
  planNameSnapshot: string;
  billingCycle: BillingCycle;
  invoiceType: SubscriptionInvoiceType;
  status: SubscriptionInvoiceStatus;
  subtotalAmount: number;
  prorationCreditAmount: number;
  taxAmount: number;
  totalAmount: number;
  currencyCode: string;
  periodStartUtc: string;
  periodEndUtc: string;
  issuedAtUtc: string;
  dueAtUtc: string;
  paidAtUtc?: string | null;
  paymentReference?: string | null;
  lineItemsJson: string;
}

export interface SubscriptionPlanChangeResultDto {
  changeType: string;
  previousPlanCode: string;
  newPlanCode: string;
  prorationCreditAmount: number;
  newChargeAmount: number;
  invoice?: SubscriptionInvoiceDto | null;
}

export interface UsageMetricPointDto {
  metricType: UsageMetricType;
  periodKey: string;
  totalQuantity: number;
  unit: string;
  lastRecordedAtUtc?: string | null;
}

export interface TenantMeteringSummaryDto {
  collegeId: string;
  currentPeriodKey: string;
  currentPeriodMetrics: UsageMetricPointDto[];
  recentRecords: UsageMetricPointDto[];
}

export interface TenantOnboardingTaskDto {
  id: string;
  taskKey: string;
  title: string;
  description: string;
  displayOrder: number;
  status: OnboardingTaskStatus;
  completedAtUtc?: string | null;
  notes?: string | null;
}

export interface OnboardingAutomationResultDto {
  collegeId: string;
  tasksCompleted: number;
  totalTasks: number;
  tasks: TenantOnboardingTaskDto[];
}

export interface TenantCustomDomainDto {
  id: string;
  domainName: string;
  verificationMethod: string;
  verificationToken: string;
  status: CustomDomainStatus;
  isPrimary: boolean;
  verifiedAtUtc?: string | null;
  sslProvisionedAtUtc?: string | null;
  lastCheckedAtUtc?: string | null;
}

export interface TenantWhiteLabelProfileDto {
  id: string;
  collegeId: string;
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
}

export interface TenantIntegrationDto {
  id: string;
  providerKey: string;
  category: string;
  displayName: string;
  isEnabled: boolean;
  endpointUrl?: string | null;
  settingsJson: string;
  hasSecret: boolean;
  secretMaskHint?: string | null;
  lastVerifiedAtUtc?: string | null;
}

export interface TenantWebhookDto {
  id: string;
  name: string;
  targetUrl: string;
  eventsCsv: string;
  secretPrefix: string;
  isActive: boolean;
  maxRetries: number;
  consecutiveFailures: number;
  lastTriggeredAtUtc?: string | null;
}

export interface CreatedWebhookResponse {
  webhook: TenantWebhookDto;
  plaintextSigningSecret: string;
}

export interface TenantWebhookDeliveryDto {
  id: string;
  webhookSubscriptionId: string;
  eventType: string;
  signatureHeader: string;
  httpStatusCode: number;
  responseBodySnippet?: string | null;
  succeeded: boolean;
  attemptCount: number;
  durationMs: number;
  deliveredAtUtc: string;
}

export interface TenantApiKeyDto {
  id: string;
  name: string;
  keyPrefix: string;
  scopesCsv: string;
  rateLimitPerMinute: number;
  expiresAtUtc?: string | null;
  lastUsedAtUtc?: string | null;
  lastUsedIp?: string | null;
  isRevoked: boolean;
  revokedAtUtc?: string | null;
  revokedReason?: string | null;
}

export interface CreatedApiKeyResponse {
  apiKey: TenantApiKeyDto;
  rawApiKey: string;
}

export interface MaintenanceStatusDto {
  isEnabled: boolean;
  title: string;
  message: string;
  scheduledStartUtc?: string | null;
  scheduledEndUtc?: string | null;
  allowPlatformAdmins: boolean;
  allowedIpAddressesCsv?: string | null;
  isCurrentlyInMaintenance: boolean;
  updatedByEmail: string;
  updatedAtUtc?: string | null;
}

export interface PlatformAnnouncementDto {
  id: string;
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
}

export interface PlatformFeatureFlagDto {
  id: string;
  key: string;
  name: string;
  description: string;
  category: string;
  isEnabledGlobally: boolean;
  rolloutPercentage: number;
  allowedPlanCodesCsv?: string | null;
  allowedTenantIdsCsv?: string | null;
  blockedTenantIdsCsv?: string | null;
}

export interface FeatureFlagEvaluationDto {
  flagKey: string;
  tenantId: string;
  planCode?: string | null;
  isEnabled: boolean;
}

export interface TenantOffboardingRequestDto {
  id: string;
  collegeId: string;
  collegeName: string;
  reason: string;
  requestedByEmail: string;
  status: OffboardingStatus;
  scheduledDeletionUtc: string;
  finalDataExportId?: string | null;
  subscriptionCancelled: boolean;
  apiKeysRevoked: boolean;
  webhooksDisabled: boolean;
  completedAtUtc?: string | null;
  completedBy?: string | null;
  notes?: string | null;
}

export interface SaasSupportTicketDto {
  id: string;
  collegeId: string;
  collegeName: string;
  ticketNumber: string;
  subject: string;
  category: SaasTicketCategory;
  priority: SaasTicketPriority;
  status: SaasTicketStatus;
  createdByEmail: string;
  assignedToEmail?: string | null;
  slaDueAtUtc: string;
  firstResponseAtUtc?: string | null;
  resolvedAtUtc?: string | null;
  createdAtUtc: string;
}

export interface SaasSupportTicketMessageDto {
  id: string;
  supportTicketId: string;
  authorEmail: string;
  authorRole: string;
  body: string;
  isInternalNote: boolean;
  createdAtUtc: string;
}

export interface SaasSupportTicketDetailDto {
  ticket: SaasSupportTicketDto;
  messages: SaasSupportTicketMessageDto[];
}

export interface AuditSummaryMetricDto {
  label: string;
  count: number;
}

export interface PlatformAuditEventDto {
  id: string;
  source: string;
  tenantId?: string | null;
  tenantName: string;
  action: string;
  resourceType?: string | null;
  resourceId?: string | null;
  actorEmail: string;
  succeeded: boolean;
  occurredAtUtc: string;
  detailsJson?: string | null;
}

export interface PlatformAuditDashboardDto {
  totalEventsLast30Days: number;
  securityAlertsCount: number;
  activeCollegesCount: number;
  openSupportTicketsCount: number;
  topActions: AuditSummaryMetricDto[];
  eventsByTenant: AuditSummaryMetricDto[];
  recentEvents: PlatformAuditEventDto[];
}
