export type NotificationChannel = 'InApp' | 'Email' | 'Sms' | 'Push' | 'WhatsApp';

export type NotificationEventType =
  | 'AdmissionUpdate'
  | 'FeeReminder'
  | 'AttendanceAlert'
  | 'ExamAnnouncement'
  | 'ResultPublished'
  | 'AssignmentDeadline'
  | 'LeaveApproval'
  | 'LibraryReminder'
  | 'CollegeAnnouncement'
  | 'SystemAlert';

export type NotificationDeliveryStatus =
  | 'Queued'
  | 'Scheduled'
  | 'Processing'
  | 'Delivered'
  | 'Retrying'
  | 'Failed'
  | 'DeadLettered'
  | 'SuppressedByPreference';

export type NotificationPriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type AutomationJobStatus = 'Scheduled' | 'Running' | 'Completed' | 'Paused' | 'Failed';

export interface NotificationTemplateDto {
  id: string;
  code: string;
  name: string;
  eventType: NotificationEventType;
  channel: NotificationChannel;
  subjectTemplate: string;
  bodyTemplate: string;
  locale: string;
  isActive: boolean;
}

export interface CreateNotificationTemplateRequest {
  collegeId?: string | null;
  code: string;
  name: string;
  eventType: NotificationEventType;
  channel: NotificationChannel;
  subjectTemplate: string;
  bodyTemplate: string;
  locale?: string | null;
}

export interface TenantChannelConfigurationDto {
  id: string;
  channel: NotificationChannel;
  isEnabled: boolean;
  isAuthorized: boolean;
  providerName: string;
  senderIdentifier?: string | null;
  maxRetries: number;
  baseRetryDelaySeconds: number;
  dailyRateLimit: number;
}

export interface UpsertChannelConfigRequest {
  collegeId?: string | null;
  channel: NotificationChannel;
  isEnabled: boolean;
  isAuthorized: boolean;
  providerName: string;
  senderIdentifier?: string | null;
  maxRetries: number;
  baseRetryDelaySeconds: number;
  dailyRateLimit: number;
}

export interface UserNotificationPreferenceDto {
  id: string;
  eventType: NotificationEventType;
  enableInApp: boolean;
  enableEmail: boolean;
  enableSms: boolean;
  enablePush: boolean;
  enableWhatsApp: boolean;
}

export interface NotificationMessageDto {
  id: string;
  idempotencyKey: string;
  batchId?: string | null;
  eventType: NotificationEventType;
  channel: NotificationChannel;
  priority: NotificationPriority;
  recipientUserId?: string | null;
  recipientAddress: string;
  recipientName: string;
  subject: string;
  body: string;
  actionUrl?: string | null;
  status: NotificationDeliveryStatus;
  retryCount: number;
  maxRetries: number;
  nextRetryAtUtc?: string | null;
  scheduledForUtc?: string | null;
  deliveredAtUtc?: string | null;
  readAtUtc?: string | null;
  providerMessageId?: string | null;
  lastError?: string | null;
  createdAtUtc: string;
}

export interface DispatchNotificationRequest {
  collegeId?: string | null;
  idempotencyKey?: string | null;
  eventType: NotificationEventType;
  channel: NotificationChannel;
  priority: NotificationPriority;
  recipientUserId?: string | null;
  recipientAddress: string;
  recipientName: string;
  templateCode?: string | null;
  subject?: string | null;
  body?: string | null;
  actionUrl?: string | null;
  scheduledForUtc?: string | null;
  variables?: Record<string, string> | null;
  dispatchImmediately?: boolean;
}

export interface BulkNotificationRequest {
  collegeId?: string | null;
  idempotencyKey?: string | null;
  eventType: NotificationEventType;
  channels: NotificationChannel[];
  priority: NotificationPriority;
  templateCode?: string | null;
  subject?: string | null;
  body?: string | null;
  actionUrl?: string | null;
  scheduledForUtc?: string | null;
  recipients: { userId?: string | null; address: string; name: string }[];
  variables?: Record<string, string> | null;
  dispatchImmediately?: boolean;
}

export interface NotificationDeadLetterDto {
  id: string;
  notificationMessageId: string;
  eventType: NotificationEventType;
  channel: NotificationChannel;
  idempotencyKey: string;
  failureReason: string;
  retryCount: number;
  deadLetteredAtUtc: string;
  requeuedAtUtc?: string | null;
  requeuedBy?: string | null;
}

export interface ScheduledAutomationJobDto {
  id: string;
  jobKey: string;
  name: string;
  eventType: NotificationEventType;
  targetChannelsCsv: string;
  cronOrIntervalLabel: string;
  intervalMinutes: number;
  nextRunAtUtc: string;
  lastRunAtUtc?: string | null;
  lastRunSummary?: string | null;
  templateCode?: string | null;
  status: AutomationJobStatus;
  isRecurring: boolean;
  executionCount: number;
}

export interface CreateAutomationJobRequest {
  collegeId?: string | null;
  jobKey: string;
  name: string;
  eventType: NotificationEventType;
  targetChannelsCsv: string;
  cronOrIntervalLabel: string;
  intervalMinutes: number;
  nextRunAtUtc?: string | null;
  templateCode?: string | null;
  subjectOverride?: string | null;
  bodyOverride?: string | null;
  isRecurring: boolean;
}

export interface QueueProcessSummaryDto {
  processedCount: number;
  deliveredCount: number;
  retryingCount: number;
  deadLetteredCount: number;
  suppressedCount: number;
  outboxDispatchedCount: number;
}

export interface ChannelDeliveryStatDto {
  channel: NotificationChannel;
  deliveredCount: number;
  failedOrRetryingCount: number;
  deadLetteredCount: number;
}

export interface NotificationAnalyticsDto {
  collegeName: string;
  totalMessages: number;
  deliveredCount: number;
  queuedOrScheduledCount: number;
  retryingCount: number;
  deadLetterCount: number;
  unreadInAppCount: number;
  activeAutomationJobsCount: number;
  byChannel: ChannelDeliveryStatDto[];
}
