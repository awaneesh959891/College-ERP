using System.Text.RegularExpressions;
using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Notifications;

public static partial class NotificationTemplateRenderer
{
    [GeneratedRegex(@"\{\{\s*([a-zA-Z0-9_.-]+)\s*\}\}", RegexOptions.Compiled)]
    private static partial Regex PlaceholderRegex();

    public static string Render(string template, IReadOnlyDictionary<string, string>? variables)
    {
        if (string.IsNullOrEmpty(template) || variables is null || variables.Count == 0)
        {
            return template;
        }

        var lookup = new Dictionary<string, string>(variables, StringComparer.OrdinalIgnoreCase);
        return PlaceholderRegex().Replace(template, match =>
        {
            var key = match.Groups[1].Value;
            return lookup.TryGetValue(key, out var val) ? val : match.Value;
        });
    }
}

public sealed class NotificationTemplate : AuditableEntity<Guid>, ITenantEntity
{
    private NotificationTemplate() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public NotificationEventType EventType { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public string SubjectTemplate { get; private set; } = string.Empty;
    public string BodyTemplate { get; private set; } = string.Empty;
    public string Locale { get; private set; } = "en-IN";
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static NotificationTemplate Create(
        Guid tenantId,
        string code,
        string name,
        NotificationEventType eventType,
        NotificationChannel channel,
        string subjectTemplate,
        string bodyTemplate,
        string? locale = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        EventType = eventType,
        Channel = channel,
        SubjectTemplate = subjectTemplate.Trim(),
        BodyTemplate = bodyTemplate.Trim(),
        Locale = string.IsNullOrWhiteSpace(locale) ? "en-IN" : locale.Trim(),
        IsActive = true
    };

    public void UpdateContent(string name, string subjectTemplate, string bodyTemplate, bool isActive)
    {
        Name = name.Trim();
        SubjectTemplate = subjectTemplate.Trim();
        BodyTemplate = bodyTemplate.Trim();
        IsActive = isActive;
    }
}

public sealed class TenantChannelConfiguration : AuditableEntity<Guid>, ITenantEntity
{
    private TenantChannelConfiguration() { }

    public Guid TenantId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public bool IsEnabled { get; private set; } = true;
    public bool IsAuthorized { get; private set; }
    public string ProviderName { get; private set; } = string.Empty;
    public string? SenderIdentifier { get; private set; }
    public int MaxRetries { get; private set; } = 3;
    public int BaseRetryDelaySeconds { get; private set; } = 10;
    public int DailyRateLimit { get; private set; } = 10000;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantChannelConfiguration Create(
        Guid tenantId,
        NotificationChannel channel,
        bool isEnabled,
        bool isAuthorized,
        string providerName,
        string? senderIdentifier,
        int maxRetries,
        int baseRetryDelaySeconds,
        int dailyRateLimit) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Channel = channel,
        IsEnabled = isEnabled,
        IsAuthorized = isAuthorized,
        ProviderName = string.IsNullOrWhiteSpace(providerName) ? $"Default{channel}Gateway" : providerName.Trim(),
        SenderIdentifier = string.IsNullOrWhiteSpace(senderIdentifier) ? null : senderIdentifier.Trim(),
        MaxRetries = Math.Clamp(maxRetries, 1, 10),
        BaseRetryDelaySeconds = Math.Clamp(baseRetryDelaySeconds, 1, 3600),
        DailyRateLimit = Math.Clamp(dailyRateLimit, 10, 1000000)
    };

    public void Update(
        bool isEnabled,
        bool isAuthorized,
        string providerName,
        string? senderIdentifier,
        int maxRetries,
        int baseRetryDelaySeconds,
        int dailyRateLimit)
    {
        IsEnabled = isEnabled;
        IsAuthorized = isAuthorized;
        ProviderName = string.IsNullOrWhiteSpace(providerName) ? ProviderName : providerName.Trim();
        SenderIdentifier = string.IsNullOrWhiteSpace(senderIdentifier) ? null : senderIdentifier.Trim();
        MaxRetries = Math.Clamp(maxRetries, 1, 10);
        BaseRetryDelaySeconds = Math.Clamp(baseRetryDelaySeconds, 1, 3600);
        DailyRateLimit = Math.Clamp(dailyRateLimit, 10, 1000000);
    }
}

public sealed class UserNotificationPreference : AuditableEntity<Guid>, ITenantEntity
{
    private UserNotificationPreference() { }

    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public NotificationEventType EventType { get; private set; }
    public bool EnableInApp { get; private set; } = true;
    public bool EnableEmail { get; private set; } = true;
    public bool EnableSms { get; private set; } = true;
    public bool EnablePush { get; private set; } = true;
    public bool EnableWhatsApp { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static UserNotificationPreference Create(
        Guid tenantId,
        Guid userId,
        NotificationEventType eventType,
        bool enableInApp = true,
        bool enableEmail = true,
        bool enableSms = true,
        bool enablePush = true,
        bool enableWhatsApp = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        UserId = userId,
        EventType = eventType,
        EnableInApp = enableInApp,
        EnableEmail = enableEmail,
        EnableSms = enableSms,
        EnablePush = enablePush,
        EnableWhatsApp = enableWhatsApp
    };

    public void Update(bool enableInApp, bool enableEmail, bool enableSms, bool enablePush, bool enableWhatsApp)
    {
        EnableInApp = enableInApp;
        EnableEmail = enableEmail;
        EnableSms = enableSms;
        EnablePush = enablePush;
        EnableWhatsApp = enableWhatsApp;
    }

    public bool IsChannelEnabled(NotificationChannel channel) => channel switch
    {
        NotificationChannel.InApp => EnableInApp,
        NotificationChannel.Email => EnableEmail,
        NotificationChannel.Sms => EnableSms,
        NotificationChannel.Push => EnablePush,
        NotificationChannel.WhatsApp => EnableWhatsApp,
        _ => true
    };
}

public sealed class NotificationMessage : AuditableEntity<Guid>, ITenantEntity
{
    private NotificationMessage() { }

    public Guid TenantId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid? BatchId { get; private set; }
    public NotificationEventType EventType { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public NotificationPriority Priority { get; private set; } = NotificationPriority.Normal;
    public Guid? RecipientUserId { get; private set; }
    public string RecipientAddress { get; private set; } = string.Empty;
    public string RecipientName { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string? ActionUrl { get; private set; }
    public NotificationDeliveryStatus Status { get; private set; } = NotificationDeliveryStatus.Queued;
    public int RetryCount { get; private set; }
    public int MaxRetries { get; private set; } = 3;
    public DateTimeOffset? NextRetryAtUtc { get; private set; }
    public DateTimeOffset? ScheduledForUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? DeadLetteredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static NotificationMessage Create(
        Guid tenantId,
        string idempotencyKey,
        Guid? batchId,
        NotificationEventType eventType,
        NotificationChannel channel,
        NotificationPriority priority,
        Guid? recipientUserId,
        string recipientAddress,
        string recipientName,
        string subject,
        string body,
        string? actionUrl,
        DateTimeOffset? scheduledForUtc,
        DateTimeOffset now,
        int maxRetries = 3)
    {
        var isFuture = scheduledForUtc.HasValue && scheduledForUtc.Value > now;
        return new NotificationMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IdempotencyKey = idempotencyKey.Trim(),
            BatchId = batchId,
            EventType = eventType,
            Channel = channel,
            Priority = priority,
            RecipientUserId = recipientUserId,
            RecipientAddress = recipientAddress.Trim(),
            RecipientName = string.IsNullOrWhiteSpace(recipientName) ? recipientAddress.Trim() : recipientName.Trim(),
            Subject = subject.Trim(),
            Body = body.Trim(),
            ActionUrl = string.IsNullOrWhiteSpace(actionUrl) ? null : actionUrl.Trim(),
            ScheduledForUtc = scheduledForUtc,
            Status = isFuture ? NotificationDeliveryStatus.Scheduled : NotificationDeliveryStatus.Queued,
            MaxRetries = Math.Clamp(maxRetries, 1, 10)
        };
    }

    public void MarkProcessing() => Status = NotificationDeliveryStatus.Processing;

    public void MarkDelivered(string? providerMessageId, DateTimeOffset now)
    {
        Status = NotificationDeliveryStatus.Delivered;
        ProviderMessageId = string.IsNullOrWhiteSpace(providerMessageId) ? $"MSG-{Id:N}"[..16] : providerMessageId.Trim();
        DeliveredAtUtc = now;
        NextRetryAtUtc = null;
        LastError = null;
    }

    public void MarkSuppressed(string reason)
    {
        Status = NotificationDeliveryStatus.SuppressedByPreference;
        LastError = reason.Length > 500 ? reason[..500] : reason;
    }

    public bool RecordFailureAndScheduleRetryOrDeadLetter(string error, DateTimeOffset now, int baseRetryDelaySeconds)
    {
        RetryCount++;
        LastError = error.Length > 1500 ? error[..1500] : error;

        if (RetryCount >= MaxRetries)
        {
            Status = NotificationDeliveryStatus.DeadLettered;
            DeadLetteredAtUtc = now;
            NextRetryAtUtc = null;
            return true;
        }

        var backoffSeconds = Math.Max(1, baseRetryDelaySeconds) * Math.Pow(2, RetryCount - 1);
        NextRetryAtUtc = now.AddSeconds(Math.Min(backoffSeconds, 3600));
        Status = NotificationDeliveryStatus.Retrying;
        return false;
    }

    public void RequeueFromDeadLetter(string? newRecipientAddress, DateTimeOffset now)
    {
        if (!string.IsNullOrWhiteSpace(newRecipientAddress))
        {
            RecipientAddress = newRecipientAddress.Trim();
        }
        RetryCount = 0;
        DeadLetteredAtUtc = null;
        LastError = null;
        NextRetryAtUtc = now;
        Status = NotificationDeliveryStatus.Queued;
    }

    public void MarkRead(DateTimeOffset now)
    {
        ReadAtUtc ??= now;
    }
}

public sealed class NotificationDeadLetter : AuditableEntity<Guid>, ITenantEntity
{
    private NotificationDeadLetter() { }

    public Guid TenantId { get; private set; }
    public Guid NotificationMessageId { get; private set; }
    public NotificationEventType EventType { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = "{}";
    public string FailureReason { get; private set; } = string.Empty;
    public int RetryCount { get; private set; }
    public DateTimeOffset DeadLetteredAtUtc { get; private set; }
    public DateTimeOffset? RequeuedAtUtc { get; private set; }
    public string? RequeuedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static NotificationDeadLetter Create(
        Guid tenantId,
        Guid notificationMessageId,
        NotificationEventType eventType,
        NotificationChannel channel,
        string idempotencyKey,
        string payloadJson,
        string failureReason,
        int retryCount,
        DateTimeOffset deadLetteredAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        NotificationMessageId = notificationMessageId,
        EventType = eventType,
        Channel = channel,
        IdempotencyKey = idempotencyKey,
        PayloadJson = payloadJson,
        FailureReason = failureReason.Length > 1500 ? failureReason[..1500] : failureReason,
        RetryCount = retryCount,
        DeadLetteredAtUtc = deadLetteredAtUtc
    };

    public void MarkRequeued(string actor, DateTimeOffset now)
    {
        RequeuedAtUtc = now;
        RequeuedBy = actor.Trim();
    }
}

public sealed class NotificationIdempotencyRecord : Entity<Guid>, ITenantEntity
{
    private NotificationIdempotencyRecord() { }

    public Guid TenantId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public NotificationEventType EventType { get; private set; }
    public DateTimeOffset ProcessedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static NotificationIdempotencyRecord Create(
        Guid tenantId,
        string idempotencyKey,
        NotificationEventType eventType,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        IdempotencyKey = idempotencyKey.Trim(),
        EventType = eventType,
        ProcessedAtUtc = now
    };
}

public sealed class ScheduledAutomationJob : AuditableEntity<Guid>, ITenantEntity
{
    private ScheduledAutomationJob() { }

    public Guid TenantId { get; private set; }
    public string JobKey { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public NotificationEventType EventType { get; private set; }
    public string TargetChannelsCsv { get; private set; } = "InApp,Email";
    public string CronOrIntervalLabel { get; private set; } = "Daily";
    public int IntervalMinutes { get; private set; } = 1440;
    public DateTimeOffset NextRunAtUtc { get; private set; }
    public DateTimeOffset? LastRunAtUtc { get; private set; }
    public string? LastRunSummary { get; private set; }
    public string? TemplateCode { get; private set; }
    public string PayloadJson { get; private set; } = "{}";
    public AutomationJobStatus Status { get; private set; } = AutomationJobStatus.Scheduled;
    public bool IsRecurring { get; private set; } = true;
    public int ExecutionCount { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ScheduledAutomationJob Create(
        Guid tenantId,
        string jobKey,
        string name,
        NotificationEventType eventType,
        string targetChannelsCsv,
        string cronOrIntervalLabel,
        int intervalMinutes,
        DateTimeOffset nextRunAtUtc,
        string? templateCode,
        string payloadJson,
        bool isRecurring) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        JobKey = jobKey.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        EventType = eventType,
        TargetChannelsCsv = string.IsNullOrWhiteSpace(targetChannelsCsv) ? "InApp,Email" : targetChannelsCsv.Trim(),
        CronOrIntervalLabel = string.IsNullOrWhiteSpace(cronOrIntervalLabel) ? "Every 24h" : cronOrIntervalLabel.Trim(),
        IntervalMinutes = Math.Clamp(intervalMinutes, 5, 43200),
        NextRunAtUtc = nextRunAtUtc,
        TemplateCode = string.IsNullOrWhiteSpace(templateCode) ? null : templateCode.Trim().ToUpperInvariant(),
        PayloadJson = string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson,
        Status = AutomationJobStatus.Scheduled,
        IsRecurring = isRecurring
    };

    public void MarkExecuted(DateTimeOffset now, string summary)
    {
        LastRunAtUtc = now;
        LastRunSummary = summary.Length > 500 ? summary[..500] : summary;
        ExecutionCount++;
        if (IsRecurring)
        {
            NextRunAtUtc = now.AddMinutes(IntervalMinutes);
            Status = AutomationJobStatus.Scheduled;
        }
        else
        {
            Status = AutomationJobStatus.Completed;
        }
    }

    public void SetStatus(AutomationJobStatus status) => Status = status;
}
