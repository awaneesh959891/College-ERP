using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Domain.Notifications;

namespace CollegeERP.Application.Notifications.Abstractions;

public sealed record ChannelDeliveryResult(
    bool Succeeded,
    string? ProviderMessageId,
    string? ErrorMessage);

public interface INotificationChannelProvider
{
    NotificationChannel Channel { get; }

    Task<ChannelDeliveryResult> SendAsync(
        NotificationMessage message,
        TenantChannelConfiguration? channelConfiguration,
        CancellationToken cancellationToken = default);
}

public interface IRealTimeNotificationPublisher
{
    Task PublishToUserAsync(
        Guid tenantId,
        Guid userId,
        NotificationMessageDto message,
        int unreadCount,
        CancellationToken cancellationToken = default);

    Task PublishToTenantAsync(
        Guid tenantId,
        NotificationMessageDto message,
        CancellationToken cancellationToken = default);
}

public interface IBackgroundJobScheduler
{
    Task<ScheduledAutomationJobDto> ScheduleAutomationJobAsync(
        CreateAutomationJobRequest request,
        CancellationToken cancellationToken = default);

    Task<int> ExecuteDueAutomationJobsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationTemplateDto>> GetTemplatesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<NotificationTemplateDto> UpsertTemplateAsync(CreateNotificationTemplateRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantChannelConfigurationDto>> GetChannelConfigurationsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TenantChannelConfigurationDto> UpsertChannelConfigurationAsync(UpsertChannelConfigRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserNotificationPreferenceDto>> GetMyPreferencesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<UserNotificationPreferenceDto> UpsertMyPreferenceAsync(UpsertUserNotificationPreferenceRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationMessageDto>> GetMyInboxAsync(Guid? collegeId, int take = 50, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<NotificationMessageDto> MarkAsReadAsync(Guid messageId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(Guid? collegeId, CancellationToken cancellationToken = default);

    Task<NotificationMessageDto> DispatchAsync(DispatchNotificationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationMessageDto>> DispatchBulkAsync(BulkNotificationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationMessageDto>> GetHistoryAsync(Guid? collegeId, NotificationChannel? channel, NotificationDeliveryStatus? status, int take = 100, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationDeadLetterDto>> GetDeadLettersAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<NotificationMessageDto> ReplayDeadLetterAsync(Guid deadLetterId, ReplayDeadLetterRequest request, CancellationToken cancellationToken = default);

    Task<QueueProcessSummaryDto> ProcessPendingQueueAsync(Guid? collegeId, int batchSize = 100, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduledAutomationJobDto>> GetAutomationJobsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ScheduledAutomationJobDto> RunAutomationJobNowAsync(Guid jobId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<NotificationAnalyticsDto> GetAnalyticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}
