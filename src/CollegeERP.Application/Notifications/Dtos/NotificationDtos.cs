using CollegeERP.Domain.Notifications;

namespace CollegeERP.Application.Notifications.Dtos;

public sealed record NotificationTemplateDto(
    Guid Id,
    string Code,
    string Name,
    NotificationEventType EventType,
    NotificationChannel Channel,
    string SubjectTemplate,
    string BodyTemplate,
    string Locale,
    bool IsActive);

public sealed record CreateNotificationTemplateRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    NotificationEventType EventType,
    NotificationChannel Channel,
    string SubjectTemplate,
    string BodyTemplate,
    string? Locale);

public sealed record TenantChannelConfigurationDto(
    Guid Id,
    NotificationChannel Channel,
    bool IsEnabled,
    bool IsAuthorized,
    string ProviderName,
    string? SenderIdentifier,
    int MaxRetries,
    int BaseRetryDelaySeconds,
    int DailyRateLimit);

public sealed record UpsertChannelConfigRequest(
    Guid? CollegeId,
    NotificationChannel Channel,
    bool IsEnabled,
    bool IsAuthorized,
    string ProviderName,
    string? SenderIdentifier,
    int MaxRetries,
    int BaseRetryDelaySeconds,
    int DailyRateLimit);

public sealed record UserNotificationPreferenceDto(
    Guid Id,
    NotificationEventType EventType,
    bool EnableInApp,
    bool EnableEmail,
    bool EnableSms,
    bool EnablePush,
    bool EnableWhatsApp);

public sealed record UpsertUserNotificationPreferenceRequest(
    Guid? CollegeId,
    NotificationEventType EventType,
    bool EnableInApp,
    bool EnableEmail,
    bool EnableSms,
    bool EnablePush,
    bool EnableWhatsApp);

public sealed record NotificationMessageDto(
    Guid Id,
    string IdempotencyKey,
    Guid? BatchId,
    NotificationEventType EventType,
    NotificationChannel Channel,
    NotificationPriority Priority,
    Guid? RecipientUserId,
    string RecipientAddress,
    string RecipientName,
    string Subject,
    string Body,
    string? ActionUrl,
    NotificationDeliveryStatus Status,
    int RetryCount,
    int MaxRetries,
    DateTimeOffset? NextRetryAtUtc,
    DateTimeOffset? ScheduledForUtc,
    DateTimeOffset? DeliveredAtUtc,
    DateTimeOffset? ReadAtUtc,
    string? ProviderMessageId,
    string? LastError,
    DateTimeOffset CreatedAtUtc);

public sealed record DispatchNotificationRequest(
    Guid? CollegeId,
    string? IdempotencyKey,
    NotificationEventType EventType,
    NotificationChannel Channel,
    NotificationPriority Priority,
    Guid? RecipientUserId,
    string RecipientAddress,
    string RecipientName,
    string? TemplateCode,
    string? Subject,
    string? Body,
    string? ActionUrl,
    DateTimeOffset? ScheduledForUtc,
    IReadOnlyDictionary<string, string>? Variables,
    bool DispatchImmediately = true);

public sealed record BulkRecipientInput(
    Guid? UserId,
    string Address,
    string Name);

public sealed record BulkNotificationRequest(
    Guid? CollegeId,
    string? IdempotencyKey,
    NotificationEventType EventType,
    IReadOnlyList<NotificationChannel> Channels,
    NotificationPriority Priority,
    string? TemplateCode,
    string? Subject,
    string? Body,
    string? ActionUrl,
    DateTimeOffset? ScheduledForUtc,
    IReadOnlyList<BulkRecipientInput> Recipients,
    IReadOnlyDictionary<string, string>? Variables,
    bool DispatchImmediately = true);

public sealed record NotificationDeadLetterDto(
    Guid Id,
    Guid NotificationMessageId,
    NotificationEventType EventType,
    NotificationChannel Channel,
    string IdempotencyKey,
    string FailureReason,
    int RetryCount,
    DateTimeOffset DeadLetteredAtUtc,
    DateTimeOffset? RequeuedAtUtc,
    string? RequeuedBy);

public sealed record ReplayDeadLetterRequest(
    Guid? CollegeId,
    string? UpdatedRecipientAddress,
    bool DispatchImmediately = true);

public sealed record ScheduledAutomationJobDto(
    Guid Id,
    string JobKey,
    string Name,
    NotificationEventType EventType,
    string TargetChannelsCsv,
    string CronOrIntervalLabel,
    int IntervalMinutes,
    DateTimeOffset NextRunAtUtc,
    DateTimeOffset? LastRunAtUtc,
    string? LastRunSummary,
    string? TemplateCode,
    AutomationJobStatus Status,
    bool IsRecurring,
    int ExecutionCount);

public sealed record CreateAutomationJobRequest(
    Guid? CollegeId,
    string JobKey,
    string Name,
    NotificationEventType EventType,
    string TargetChannelsCsv,
    string CronOrIntervalLabel,
    int IntervalMinutes,
    DateTimeOffset? NextRunAtUtc,
    string? TemplateCode,
    string? SubjectOverride,
    string? BodyOverride,
    bool IsRecurring);

public sealed record QueueProcessSummaryDto(
    int ProcessedCount,
    int DeliveredCount,
    int RetryingCount,
    int DeadLetteredCount,
    int SuppressedCount,
    int OutboxDispatchedCount);

public sealed record ChannelDeliveryStatDto(
    NotificationChannel Channel,
    int DeliveredCount,
    int FailedOrRetryingCount,
    int DeadLetteredCount);

public sealed record NotificationAnalyticsDto(
    string CollegeName,
    int TotalMessages,
    int DeliveredCount,
    int QueuedOrScheduledCount,
    int RetryingCount,
    int DeadLetterCount,
    int UnreadInAppCount,
    int ActiveAutomationJobsCount,
    IReadOnlyList<ChannelDeliveryStatDto> ByChannel);
