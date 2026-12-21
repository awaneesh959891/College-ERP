using System.Security.Claims;
using System.Text.Json;
using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Api.Services;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/notifications")]
[Produces("application/json", "application/problem+json")]
public sealed class NotificationsController(
    INotificationService notificationService,
    IBackgroundJobScheduler backgroundJobScheduler,
    NotificationStreamBus streamBus) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet("inbox")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<IReadOnlyList<NotificationMessageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationMessageDto>>> GetInbox(
        [FromQuery] Guid? collegeId,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetMyInboxAsync(collegeId, take, cancellationToken));

    [HttpGet("unread-count")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> GetUnreadCount(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetUnreadCountAsync(collegeId, cancellationToken));

    [HttpPost("inbox/{messageId:guid}/read")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<NotificationMessageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationMessageDto>> MarkAsRead(
        Guid messageId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.MarkAsReadAsync(messageId, collegeId, cancellationToken));

    [HttpPost("inbox/read-all")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> MarkAllAsRead(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.MarkAllAsReadAsync(collegeId, cancellationToken));

    [HttpGet("stream")]
    [HasPermission(Permissions.Notifications.Self)]
    public async Task StreamLiveNotifications(CancellationToken cancellationToken)
    {
        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        var userRaw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userRaw, out var userId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await Response.WriteAsync("event: connected\ndata: {\"status\":\"ok\"}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);

        var reader = streamBus.SubscribeUser(userId);
        await foreach (var evt in reader.ReadAllAsync(cancellationToken))
        {
            var json = JsonSerializer.Serialize(evt, JsonOptions);
            await Response.WriteAsync($"event: notification\ndata: {json}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    [HttpGet("preferences")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<IReadOnlyList<UserNotificationPreferenceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserNotificationPreferenceDto>>> GetPreferences(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetMyPreferencesAsync(collegeId, cancellationToken));

    [HttpPut("preferences")]
    [HasPermission(Permissions.Notifications.Self)]
    [ProducesResponseType<UserNotificationPreferenceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserNotificationPreferenceDto>> UpsertPreference(
        [FromBody] UpsertUserNotificationPreferenceRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.UpsertMyPreferenceAsync(request, cancellationToken));

    [HttpGet("templates")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<IReadOnlyList<NotificationTemplateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationTemplateDto>>> GetTemplates(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetTemplatesAsync(collegeId, cancellationToken));

    [HttpPost("templates")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<NotificationTemplateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<NotificationTemplateDto>> UpsertTemplate(
        [FromBody] CreateNotificationTemplateRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await notificationService.UpsertTemplateAsync(request, cancellationToken));

    [HttpGet("channels")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<IReadOnlyList<TenantChannelConfigurationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantChannelConfigurationDto>>> GetChannels(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetChannelConfigurationsAsync(collegeId, cancellationToken));

    [HttpPut("channels")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<TenantChannelConfigurationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantChannelConfigurationDto>> UpsertChannel(
        [FromBody] UpsertChannelConfigRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.UpsertChannelConfigurationAsync(request, cancellationToken));

    [HttpPost("dispatch")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<NotificationMessageDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<NotificationMessageDto>> Dispatch(
        [FromBody] DispatchNotificationRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await notificationService.DispatchAsync(request, cancellationToken));

    [HttpPost("dispatch/bulk")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<IReadOnlyList<NotificationMessageDto>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<IReadOnlyList<NotificationMessageDto>>> DispatchBulk(
        [FromBody] BulkNotificationRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await notificationService.DispatchBulkAsync(request, cancellationToken));

    [HttpGet("history")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<IReadOnlyList<NotificationMessageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationMessageDto>>> GetHistory(
        [FromQuery] Guid? collegeId,
        [FromQuery] NotificationChannel? channel,
        [FromQuery] NotificationDeliveryStatus? status,
        [FromQuery] int take = 100,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetHistoryAsync(collegeId, channel, status, take, cancellationToken));

    [HttpGet("dead-letters")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<IReadOnlyList<NotificationDeadLetterDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationDeadLetterDto>>> GetDeadLetters(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetDeadLettersAsync(collegeId, cancellationToken));

    [HttpPost("dead-letters/{deadLetterId:guid}/replay")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<NotificationMessageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationMessageDto>> ReplayDeadLetter(
        Guid deadLetterId,
        [FromBody] ReplayDeadLetterRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.ReplayDeadLetterAsync(deadLetterId, request, cancellationToken));

    [HttpPost("process-queue")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<QueueProcessSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<QueueProcessSummaryDto>> ProcessQueue(
        [FromQuery] Guid? collegeId,
        [FromQuery] int batchSize = 100,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.ProcessPendingQueueAsync(collegeId, batchSize, cancellationToken));

    [HttpGet("automation-jobs")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<IReadOnlyList<ScheduledAutomationJobDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ScheduledAutomationJobDto>>> GetAutomationJobs(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetAutomationJobsAsync(collegeId, cancellationToken));

    [HttpPost("automation-jobs")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<ScheduledAutomationJobDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ScheduledAutomationJobDto>> ScheduleAutomationJob(
        [FromBody] CreateAutomationJobRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await backgroundJobScheduler.ScheduleAutomationJobAsync(request, cancellationToken));

    [HttpPost("automation-jobs/{jobId:guid}/run")]
    [HasPermission(Permissions.Notifications.Manage)]
    [ProducesResponseType<ScheduledAutomationJobDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ScheduledAutomationJobDto>> RunAutomationJobNow(
        Guid jobId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.RunAutomationJobNowAsync(jobId, collegeId, cancellationToken));

    [HttpGet("analytics")]
    [HasPermission(Permissions.Notifications.Read)]
    [ProducesResponseType<NotificationAnalyticsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationAnalyticsDto>> GetAnalytics(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetAnalyticsAsync(collegeId, cancellationToken));
}
