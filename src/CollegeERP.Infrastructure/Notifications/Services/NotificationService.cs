using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Platform;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Notifications.Services;

internal sealed class NotificationService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    IEnumerable<INotificationChannelProvider> providers,
    IRealTimeNotificationPublisher realTimePublisher) : INotificationService, IBackgroundJobScheduler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<NotificationTemplateDto>> GetTemplatesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return [];
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.NotificationTemplates.AsNoTracking()
            .Where(t => t.TenantId == tenantId)
            .OrderBy(t => t.EventType).ThenBy(t => t.Channel)
            .Select(t => new NotificationTemplateDto(t.Id, t.Code, t.Name, t.EventType, t.Channel, t.SubjectTemplate, t.BodyTemplate, t.Locale, t.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<NotificationTemplateDto> UpsertTemplateAsync(
        CreateNotificationTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        var existing = await dbContext.NotificationTemplates
            .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code && t.Channel == request.Channel, cancellationToken);

        if (existing is null)
        {
            existing = NotificationTemplate.Create(
                tenantId, code, request.Name, request.EventType, request.Channel,
                request.SubjectTemplate, request.BodyTemplate, request.Locale);
            dbContext.NotificationTemplates.Add(existing);
        }
        else
        {
            existing.UpdateContent(request.Name, request.SubjectTemplate, request.BodyTemplate, true);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("notifications.template_saved", nameof(NotificationTemplate), existing.Id.ToString(), new { existing.Code, existing.Channel }, tenantId, cancellationToken: cancellationToken);

        return new NotificationTemplateDto(existing.Id, existing.Code, existing.Name, existing.EventType, existing.Channel, existing.SubjectTemplate, existing.BodyTemplate, existing.Locale, existing.IsActive);
    }

    public async Task<IReadOnlyList<TenantChannelConfigurationDto>> GetChannelConfigurationsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return Enum.GetValues<NotificationChannel>()
                .Select(ch =>
                {
                    var defaultEnabled = ch != NotificationChannel.WhatsApp;
                    var defaultAuth = ch != NotificationChannel.WhatsApp;
                    return new TenantChannelConfigurationDto(Guid.Empty, ch, defaultEnabled, defaultAuth, $"Default{ch}Gateway", null, 3, 10, 10000);
                }).ToList();
        }
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var stored = await dbContext.TenantChannelConfigurations.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Channel, c => c, cancellationToken);

        return Enum.GetValues<NotificationChannel>()
            .Select(ch =>
            {
                if (stored.TryGetValue(ch, out var c))
                {
                    return new TenantChannelConfigurationDto(c.Id, c.Channel, c.IsEnabled, c.IsAuthorized, c.ProviderName, c.SenderIdentifier, c.MaxRetries, c.BaseRetryDelaySeconds, c.DailyRateLimit);
                }

                // WhatsApp requires explicit tenant authorization; other built-in channels start enabled.
                var defaultEnabled = ch != NotificationChannel.WhatsApp;
                var defaultAuth = ch != NotificationChannel.WhatsApp;
                return new TenantChannelConfigurationDto(Guid.Empty, ch, defaultEnabled, defaultAuth, $"Default{ch}Gateway", null, 3, 10, 10000);
            }).ToList();
    }

    public async Task<TenantChannelConfigurationDto> UpsertChannelConfigurationAsync(
        UpsertChannelConfigRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cfg = await dbContext.TenantChannelConfigurations
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Channel == request.Channel, cancellationToken);

        if (cfg is null)
        {
            cfg = TenantChannelConfiguration.Create(
                tenantId, request.Channel, request.IsEnabled, request.IsAuthorized,
                request.ProviderName, request.SenderIdentifier, request.MaxRetries,
                request.BaseRetryDelaySeconds, request.DailyRateLimit);
            dbContext.TenantChannelConfigurations.Add(cfg);
        }
        else
        {
            cfg.Update(request.IsEnabled, request.IsAuthorized, request.ProviderName, request.SenderIdentifier, request.MaxRetries, request.BaseRetryDelaySeconds, request.DailyRateLimit);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("notifications.channel_updated", nameof(TenantChannelConfiguration), cfg.Id.ToString(), new { cfg.Channel, cfg.IsEnabled, cfg.IsAuthorized }, tenantId, cancellationToken: cancellationToken);

        return new TenantChannelConfigurationDto(cfg.Id, cfg.Channel, cfg.IsEnabled, cfg.IsAuthorized, cfg.ProviderName, cfg.SenderIdentifier, cfg.MaxRetries, cfg.BaseRetryDelaySeconds, cfg.DailyRateLimit);
    }

    public async Task<IReadOnlyList<UserNotificationPreferenceDto>> GetMyPreferencesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return Enum.GetValues<NotificationEventType>()
                .Select(ev => new UserNotificationPreferenceDto(Guid.Empty, ev, true, true, true, true, true))
                .ToList();
        }
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var stored = await dbContext.UserNotificationPreferences.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.UserId == userId)
            .ToDictionaryAsync(p => p.EventType, p => p, cancellationToken);

        return Enum.GetValues<NotificationEventType>()
            .Select(ev => stored.TryGetValue(ev, out var p)
                ? new UserNotificationPreferenceDto(p.Id, p.EventType, p.EnableInApp, p.EnableEmail, p.EnableSms, p.EnablePush, p.EnableWhatsApp)
                : new UserNotificationPreferenceDto(Guid.Empty, ev, true, true, true, true, true))
            .ToList();
    }

    public async Task<UserNotificationPreferenceDto> UpsertMyPreferenceAsync(
        UpsertUserNotificationPreferenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var pref = await dbContext.UserNotificationPreferences
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.UserId == userId && p.EventType == request.EventType, cancellationToken);

        if (pref is null)
        {
            pref = UserNotificationPreference.Create(
                tenantId, userId, request.EventType,
                request.EnableInApp, request.EnableEmail, request.EnableSms, request.EnablePush, request.EnableWhatsApp);
            dbContext.UserNotificationPreferences.Add(pref);
        }
        else
        {
            pref.Update(request.EnableInApp, request.EnableEmail, request.EnableSms, request.EnablePush, request.EnableWhatsApp);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new UserNotificationPreferenceDto(pref.Id, pref.EventType, pref.EnableInApp, pref.EnableEmail, pref.EnableSms, pref.EnablePush, pref.EnableWhatsApp);
    }

    public async Task<IReadOnlyList<NotificationMessageDto>> GetMyInboxAsync(
        Guid? collegeId,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return [];
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var boundedTake = Math.Clamp(take, 1, 200);

        var rows = await dbContext.NotificationMessages.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.Channel == NotificationChannel.InApp &&
                        m.Status == NotificationDeliveryStatus.Delivered &&
                        (m.RecipientUserId == userId || (email != null && m.RecipientAddress.ToLower() == email)))
            .OrderByDescending(m => m.DeliveredAtUtc ?? m.CreatedAtUtc)
            .Take(boundedTake)
            .ToListAsync(cancellationToken);

        return rows.Select(MapDto).ToList();
    }

    public async Task<int> GetUnreadCountAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return 0;
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();

        return await dbContext.NotificationMessages.AsNoTracking()
            .CountAsync(m => m.TenantId == tenantId && m.Channel == NotificationChannel.InApp &&
                             m.Status == NotificationDeliveryStatus.Delivered && m.ReadAtUtc == null &&
                             (m.RecipientUserId == userId || (email != null && m.RecipientAddress.ToLower() == email)),
                cancellationToken);
    }

    public async Task<NotificationMessageDto> MarkAsReadAsync(
        Guid messageId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();

        var msg = await dbContext.NotificationMessages
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == messageId &&
                                      (m.RecipientUserId == userId || (email != null && m.RecipientAddress.ToLower() == email)),
                cancellationToken)
            ?? throw new NotFoundException(nameof(NotificationMessage), messageId);

        msg.MarkRead(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapDto(msg);
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return 0;
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var userId = ResolveCurrentUserId();
        var email = currentUserService.Email?.Trim().ToLowerInvariant();
        var now = dateTimeProvider.UtcNow;

        var unread = await dbContext.NotificationMessages
            .Where(m => m.TenantId == tenantId && m.Channel == NotificationChannel.InApp &&
                        m.Status == NotificationDeliveryStatus.Delivered && m.ReadAtUtc == null &&
                        (m.RecipientUserId == userId || (email != null && m.RecipientAddress.ToLower() == email)))
            .ToListAsync(cancellationToken);

        foreach (var msg in unread)
        {
            msg.MarkRead(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return unread.Count;
    }

    public async Task<NotificationMessageDto> DispatchAsync(
        DispatchNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var idemKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"NTF-{Guid.NewGuid():N}"
            : request.IdempotencyKey.Trim();

        // Idempotent deduplication check
        if (await dbContext.NotificationIdempotencyRecords.AsNoTracking()
            .AnyAsync(r => r.TenantId == tenantId && r.IdempotencyKey == idemKey, cancellationToken))
        {
            var existing = await dbContext.NotificationMessages.AsNoTracking()
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.IdempotencyKey == idemKey, cancellationToken);
            if (existing is not null)
            {
                return MapDto(existing);
            }
        }

        var (subject, body) = await ResolveAndRenderContentAsync(
            tenantId, request.Channel, request.TemplateCode, request.Subject, request.Body, request.Variables, cancellationToken);

        var cfg = await dbContext.TenantChannelConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Channel == request.Channel, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var msg = NotificationMessage.Create(
            tenantId,
            idemKey,
            batchId: null,
            request.EventType,
            request.Channel,
            request.Priority,
            request.RecipientUserId,
            request.RecipientAddress,
            request.RecipientName,
            subject,
            body,
            request.ActionUrl,
            request.ScheduledForUtc,
            now,
            cfg?.MaxRetries ?? 3);

        dbContext.NotificationIdempotencyRecords.Add(NotificationIdempotencyRecord.Create(tenantId, idemKey, request.EventType, now));
        dbContext.NotificationMessages.Add(msg);
        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            tenantId,
            "notification.dispatch.requested",
            JsonSerializer.Serialize(new { msg.Id, msg.EventType, msg.Channel, msg.IdempotencyKey }, JsonOptions),
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        if (request.DispatchImmediately && (!request.ScheduledForUtc.HasValue || request.ScheduledForUtc.Value <= now))
        {
            await DeliverSingleMessageAsync(tenantId, msg, cfg, now, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapDto(msg);
    }

    public async Task<IReadOnlyList<NotificationMessageDto>> DispatchBulkAsync(
        BulkNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var baseKey = string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? $"BLK-{Guid.NewGuid():N}"
            : request.IdempotencyKey.Trim();

        if (await dbContext.NotificationIdempotencyRecords.AsNoTracking()
            .AnyAsync(r => r.TenantId == tenantId && r.IdempotencyKey == baseKey, cancellationToken))
        {
            var existing = await dbContext.NotificationMessages.AsNoTracking()
                .Where(m => m.TenantId == tenantId && m.IdempotencyKey.StartsWith(baseKey))
                .ToListAsync(cancellationToken);
            if (existing.Count > 0)
            {
                return existing.Select(MapDto).ToList();
            }
        }

        var now = dateTimeProvider.UtcNow;
        var batchId = Guid.NewGuid();
        var cfgMap = await dbContext.TenantChannelConfigurations.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Channel, c => c, cancellationToken);

        dbContext.NotificationIdempotencyRecords.Add(NotificationIdempotencyRecord.Create(tenantId, baseKey, request.EventType, now));

        var createdMessages = new List<NotificationMessage>();
        var idx = 0;

        foreach (var ch in request.Channels.Distinct())
        {
            var (subject, body) = await ResolveAndRenderContentAsync(
                tenantId, ch, request.TemplateCode, request.Subject, request.Body, request.Variables, cancellationToken);
            cfgMap.TryGetValue(ch, out var cfg);

            foreach (var rec in request.Recipients)
            {
                idx++;
                var msg = NotificationMessage.Create(
                    tenantId,
                    $"{baseKey}:{idx}",
                    batchId,
                    request.EventType,
                    ch,
                    request.Priority,
                    rec.UserId,
                    rec.Address,
                    rec.Name,
                    subject,
                    body,
                    request.ActionUrl,
                    request.ScheduledForUtc,
                    now,
                    cfg?.MaxRetries ?? 3);

                createdMessages.Add(msg);
            }
        }

        dbContext.NotificationMessages.AddRange(createdMessages);
        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            tenantId,
            "notification.bulk.requested",
            JsonSerializer.Serialize(new { BatchId = batchId, Count = createdMessages.Count, request.EventType }, JsonOptions),
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        if (request.DispatchImmediately && (!request.ScheduledForUtc.HasValue || request.ScheduledForUtc.Value <= now))
        {
            foreach (var msg in createdMessages)
            {
                cfgMap.TryGetValue(msg.Channel, out var cfg);
                await DeliverSingleMessageAsync(tenantId, msg, cfg, now, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return createdMessages.Select(MapDto).ToList();
    }

    public async Task<IReadOnlyList<NotificationMessageDto>> GetHistoryAsync(
        Guid? collegeId,
        NotificationChannel? channel,
        NotificationDeliveryStatus? status,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return [];
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.NotificationMessages.AsNoTracking().Where(m => m.TenantId == tenantId);
        if (channel.HasValue) query = query.Where(m => m.Channel == channel.Value);
        if (status.HasValue) query = query.Where(m => m.Status == status.Value);

        var rows = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 300))
            .ToListAsync(cancellationToken);

        return rows.Select(MapDto).ToList();
    }

    public async Task<IReadOnlyList<NotificationDeadLetterDto>> GetDeadLettersAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return [];
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.NotificationDeadLetters.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderByDescending(d => d.DeadLetteredAtUtc)
            .Select(d => new NotificationDeadLetterDto(
                d.Id, d.NotificationMessageId, d.EventType, d.Channel, d.IdempotencyKey,
                d.FailureReason, d.RetryCount, d.DeadLetteredAtUtc, d.RequeuedAtUtc, d.RequeuedBy))
            .ToListAsync(cancellationToken);
    }

    public async Task<NotificationMessageDto> ReplayDeadLetterAsync(
        Guid deadLetterId,
        ReplayDeadLetterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var dlq = await dbContext.NotificationDeadLetters
            .FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == deadLetterId, cancellationToken)
            ?? throw new NotFoundException(nameof(NotificationDeadLetter), deadLetterId);

        var msg = await dbContext.NotificationMessages
            .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == dlq.NotificationMessageId, cancellationToken)
            ?? throw new NotFoundException(nameof(NotificationMessage), dlq.NotificationMessageId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Operations";

        dlq.MarkRequeued(actor, now);
        msg.RequeueFromDeadLetter(request.UpdatedRecipientAddress, now);

        if (request.DispatchImmediately)
        {
            var cfg = await dbContext.TenantChannelConfigurations.AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Channel == msg.Channel, cancellationToken);
            await DeliverSingleMessageAsync(tenantId, msg, cfg, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("notifications.dlq_replayed", nameof(NotificationDeadLetter), dlq.Id.ToString(), new { msg.Id, msg.Status }, tenantId, cancellationToken: cancellationToken);

        return MapDto(msg);
    }

    public async Task<QueueProcessSummaryDto> ProcessPendingQueueAsync(
        Guid? collegeId,
        int batchSize = 100,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var bounded = Math.Clamp(batchSize, 1, 500);

        var dueMessages = await dbContext.NotificationMessages
            .Where(m => m.TenantId == tenantId &&
                        (m.Status == NotificationDeliveryStatus.Queued ||
                         (m.Status == NotificationDeliveryStatus.Scheduled && m.ScheduledForUtc <= now) ||
                         (m.Status == NotificationDeliveryStatus.Retrying && (!m.NextRetryAtUtc.HasValue || m.NextRetryAtUtc <= now))))
            .OrderBy(m => m.Priority).ThenBy(m => m.CreatedAtUtc)
            .Take(bounded)
            .ToListAsync(cancellationToken);

        var cfgMap = await dbContext.TenantChannelConfigurations.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Channel, c => c, cancellationToken);

        var delivered = 0;
        var retrying = 0;
        var deadLettered = 0;
        var suppressed = 0;

        foreach (var msg in dueMessages)
        {
            cfgMap.TryGetValue(msg.Channel, out var cfg);
            await DeliverSingleMessageAsync(tenantId, msg, cfg, now, cancellationToken);
            switch (msg.Status)
            {
                case NotificationDeliveryStatus.Delivered: delivered++; break;
                case NotificationDeliveryStatus.Retrying: retrying++; break;
                case NotificationDeliveryStatus.DeadLettered: deadLettered++; break;
                case NotificationDeliveryStatus.SuppressedByPreference: suppressed++; break;
            }
        }

        // Also flush any pending notification outbox entries for this tenant
        var outboxItems = await dbContext.OutboxMessages
            .Where(o => o.TenantId == tenantId && o.ProcessedAtUtc == null && o.Type.StartsWith("notification."))
            .Take(bounded)
            .ToListAsync(cancellationToken);

        foreach (var ob in outboxItems)
        {
            ob.MarkProcessed(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new QueueProcessSummaryDto(dueMessages.Count, delivered, retrying, deadLettered, suppressed, outboxItems.Count);
    }

    public async Task<IReadOnlyList<ScheduledAutomationJobDto>> GetAutomationJobsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue) return [];
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.ScheduledAutomationJobs.AsNoTracking()
            .Where(j => j.TenantId == tenantId)
            .OrderByDescending(j => j.CreatedAtUtc)
            .Select(j => new ScheduledAutomationJobDto(
                j.Id, j.JobKey, j.Name, j.EventType, j.TargetChannelsCsv, j.CronOrIntervalLabel,
                j.IntervalMinutes, j.NextRunAtUtc, j.LastRunAtUtc, j.LastRunSummary, j.TemplateCode,
                j.Status, j.IsRecurring, j.ExecutionCount))
            .ToListAsync(cancellationToken);
    }

    public async Task<ScheduledAutomationJobDto> ScheduleAutomationJobAsync(
        CreateAutomationJobRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var jobKey = request.JobKey.Trim().ToUpperInvariant();
        if (await dbContext.ScheduledAutomationJobs.AnyAsync(j => j.TenantId == tenantId && j.JobKey == jobKey, cancellationToken))
        {
            throw new ConflictException($"Automation job '{jobKey}' already exists.");
        }

        var payloadJson = JsonSerializer.Serialize(new
        {
            Subject = request.SubjectOverride ?? $"Automated {request.EventType}",
            Body = request.BodyOverride ?? $"Automated notification dispatch for {request.EventType}."
        }, JsonOptions);

        var nextRun = request.NextRunAtUtc ?? dateTimeProvider.UtcNow;
        var job = ScheduledAutomationJob.Create(
            tenantId, jobKey, request.Name, request.EventType, request.TargetChannelsCsv,
            request.CronOrIntervalLabel, request.IntervalMinutes, nextRun, request.TemplateCode, payloadJson, request.IsRecurring);

        dbContext.ScheduledAutomationJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapJobDto(job);
    }

    public async Task<ScheduledAutomationJobDto> RunAutomationJobNowAsync(
        Guid jobId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var job = await dbContext.ScheduledAutomationJobs
            .FirstOrDefaultAsync(j => j.TenantId == tenantId && j.Id == jobId, cancellationToken)
            ?? throw new NotFoundException(nameof(ScheduledAutomationJob), jobId);

        await ExecuteAutomationJobInternalAsync(tenantId, job, cancellationToken);
        return MapJobDto(job);
    }

    public async Task<int> ExecuteDueAutomationJobsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        var query = dbContext.ScheduledAutomationJobs.IgnoreQueryFilters()
            .Where(j => !j.IsDeleted && j.Status == AutomationJobStatus.Scheduled && j.NextRunAtUtc <= now);

        if (collegeId.HasValue)
        {
            query = query.Where(j => j.TenantId == collegeId.Value);
        }

        var dueJobs = await query.Take(50).ToListAsync(cancellationToken);
        var executed = 0;

        foreach (var job in dueJobs)
        {
            using var _ = resolver.BeginScopeIfPlatform(job.TenantId);
            await ExecuteAutomationJobInternalAsync(job.TenantId, job, cancellationToken);
            executed++;
        }

        return executed;
    }

    public async Task<NotificationAnalyticsDto> GetAnalyticsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var resolvedTenantId = await resolver.TryResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (!resolvedTenantId.HasValue)
        {
            return new NotificationAnalyticsDto(
                "Platform Notifications",
                0, 0, 0, 0, 0, 0, 0,
                Enum.GetValues<NotificationChannel>()
                    .Select(ch => new ChannelDeliveryStatDto(ch, 0, 0, 0))
                    .ToList());
        }
        var tenantId = resolvedTenantId.Value;
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var messages = await dbContext.NotificationMessages.AsNoTracking().Where(m => m.TenantId == tenantId).ToListAsync(cancellationToken);
        var dlqCount = await dbContext.NotificationDeadLetters.AsNoTracking().CountAsync(d => d.TenantId == tenantId && d.RequeuedAtUtc == null, cancellationToken);
        var activeJobs = await dbContext.ScheduledAutomationJobs.AsNoTracking().CountAsync(j => j.TenantId == tenantId && j.Status == AutomationJobStatus.Scheduled, cancellationToken);
        var unreadCount = await GetUnreadCountAsync(collegeId, cancellationToken);

        var byChannel = Enum.GetValues<NotificationChannel>()
            .Select(ch =>
            {
                var sub = messages.Where(m => m.Channel == ch).ToList();
                return new ChannelDeliveryStatDto(
                    ch,
                    sub.Count(m => m.Status == NotificationDeliveryStatus.Delivered),
                    sub.Count(m => m.Status is NotificationDeliveryStatus.Retrying or NotificationDeliveryStatus.Failed),
                    sub.Count(m => m.Status == NotificationDeliveryStatus.DeadLettered));
            }).ToList();

        return new NotificationAnalyticsDto(
            college?.Name ?? "CollegeERP Notifications",
            messages.Count,
            messages.Count(m => m.Status == NotificationDeliveryStatus.Delivered),
            messages.Count(m => m.Status is NotificationDeliveryStatus.Queued or NotificationDeliveryStatus.Scheduled),
            messages.Count(m => m.Status == NotificationDeliveryStatus.Retrying),
            dlqCount,
            unreadCount,
            activeJobs,
            byChannel);
    }

    private async Task ExecuteAutomationJobInternalAsync(Guid tenantId, ScheduledAutomationJob job, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var payload = JsonSerializer.Deserialize<AutomationPayload>(job.PayloadJson, JsonOptions);
        var subject = payload?.Subject ?? $"Automated {job.EventType}";
        var body = payload?.Body ?? $"Automated notification run for {job.Name}.";

        var channels = job.TargetChannelsCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Enum.TryParse<NotificationChannel>(s, true, out var ch) ? ch : NotificationChannel.InApp)
            .Distinct()
            .ToList();

        if (channels.Count == 0) channels.Add(NotificationChannel.InApp);

        var userId = ResolveCurrentUserIdOrNull();
        var recipientEmail = currentUserService.Email ?? "system@collegeerp.local";
        var dispatched = 0;

        foreach (var ch in channels)
        {
            var idem = $"JOB-{job.JobKey}-{job.ExecutionCount + 1}-{ch}";
            if (await dbContext.NotificationIdempotencyRecords.AnyAsync(r => r.TenantId == tenantId && r.IdempotencyKey == idem, cancellationToken))
            {
                continue;
            }

            var cfg = await dbContext.TenantChannelConfigurations.AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Channel == ch, cancellationToken);

            var address = ch == NotificationChannel.Email || ch == NotificationChannel.InApp ? recipientEmail : "AutomatedRecipient";
            var msg = NotificationMessage.Create(
                tenantId, idem, null, job.EventType, ch, NotificationPriority.Normal,
                userId, address, recipientEmail, subject, body, "/notifications/center", null, now, cfg?.MaxRetries ?? 3);

            dbContext.NotificationIdempotencyRecords.Add(NotificationIdempotencyRecord.Create(tenantId, idem, job.EventType, now));
            dbContext.NotificationMessages.Add(msg);
            await DeliverSingleMessageAsync(tenantId, msg, cfg, now, cancellationToken);
            dispatched++;
        }

        job.MarkExecuted(now, $"Dispatched {dispatched} channel message(s) at {now:u}.");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task DeliverSingleMessageAsync(
        Guid tenantId,
        NotificationMessage msg,
        TenantChannelConfiguration? cfg,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        // Respect recipient's channel/event preference if RecipientUserId is known
        if (msg.RecipientUserId.HasValue)
        {
            var pref = await dbContext.UserNotificationPreferences.AsNoTracking()
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.UserId == msg.RecipientUserId.Value && p.EventType == msg.EventType, cancellationToken);

            if (pref is not null && !pref.IsChannelEnabled(msg.Channel))
            {
                msg.MarkSuppressed($"Suppressed by user preference for {msg.EventType} on {msg.Channel}.");
                return;
            }
        }

        msg.MarkProcessing();
        var provider = providers.FirstOrDefault(p => p.Channel == msg.Channel);
        if (provider is null)
        {
            msg.RecordFailureAndScheduleRetryOrDeadLetter($"No provider registered for channel '{msg.Channel}'.", now, cfg?.BaseRetryDelaySeconds ?? 10);
            return;
        }

        var result = await provider.SendAsync(msg, cfg, cancellationToken);
        if (result.Succeeded)
        {
            msg.MarkDelivered(result.ProviderMessageId, now);
            var dto = MapDto(msg);
            if (msg.Channel == NotificationChannel.InApp)
            {
                if (msg.RecipientUserId.HasValue)
                {
                    var unread = await dbContext.NotificationMessages.AsNoTracking()
                        .CountAsync(m => m.TenantId == tenantId && m.RecipientUserId == msg.RecipientUserId.Value &&
                                         m.Channel == NotificationChannel.InApp && m.Status == NotificationDeliveryStatus.Delivered && m.ReadAtUtc == null,
                            cancellationToken);
                    await realTimePublisher.PublishToUserAsync(tenantId, msg.RecipientUserId.Value, dto, unread + 1, cancellationToken);
                }
                else
                {
                    await realTimePublisher.PublishToTenantAsync(tenantId, dto, cancellationToken);
                }
            }
            return;
        }

        var movedToDlq = msg.RecordFailureAndScheduleRetryOrDeadLetter(
            result.ErrorMessage ?? "Channel delivery failed.",
            now,
            cfg?.BaseRetryDelaySeconds ?? 10);

        if (movedToDlq)
        {
            dbContext.NotificationDeadLetters.Add(NotificationDeadLetter.Create(
                tenantId,
                msg.Id,
                msg.EventType,
                msg.Channel,
                msg.IdempotencyKey,
                JsonSerializer.Serialize(new { msg.RecipientAddress, msg.Subject, msg.ActionUrl }, JsonOptions),
                msg.LastError ?? "Max retries exhausted",
                msg.RetryCount,
                now));
        }
    }

    private async Task<(string Subject, string Body)> ResolveAndRenderContentAsync(
        Guid tenantId,
        NotificationChannel channel,
        string? templateCode,
        string? explicitSubject,
        string? explicitBody,
        IReadOnlyDictionary<string, string>? variables,
        CancellationToken cancellationToken)
    {
        NotificationTemplate? tpl = null;
        if (!string.IsNullOrWhiteSpace(templateCode))
        {
            var code = templateCode.Trim().ToUpperInvariant();
            tpl = await dbContext.NotificationTemplates.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code && t.Channel == channel && t.IsActive, cancellationToken)
                ?? await dbContext.NotificationTemplates.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Code == code && t.IsActive, cancellationToken);
        }

        var rawSubject = explicitSubject ?? tpl?.SubjectTemplate ?? "CollegeERP Notification";
        var rawBody = explicitBody ?? tpl?.BodyTemplate ?? "You have a new notification.";

        return (NotificationTemplateRenderer.Render(rawSubject, variables), NotificationTemplateRenderer.Render(rawBody, variables));
    }

    private Guid ResolveCurrentUserId()
    {
        if (Guid.TryParse(currentUserService.UserId, out var userId))
        {
            return userId;
        }
        throw new UnauthorizedAccessException("Authenticated user ID claim is required.");
    }

    private Guid? ResolveCurrentUserIdOrNull()
        => Guid.TryParse(currentUserService.UserId, out var userId) ? userId : null;

    private static NotificationMessageDto MapDto(NotificationMessage m) => new(
        m.Id, m.IdempotencyKey, m.BatchId, m.EventType, m.Channel, m.Priority,
        m.RecipientUserId, m.RecipientAddress, m.RecipientName, m.Subject, m.Body,
        m.ActionUrl, m.Status, m.RetryCount, m.MaxRetries, m.NextRetryAtUtc,
        m.ScheduledForUtc, m.DeliveredAtUtc, m.ReadAtUtc, m.ProviderMessageId, m.LastError, m.CreatedAtUtc);

    private static ScheduledAutomationJobDto MapJobDto(ScheduledAutomationJob j) => new(
        j.Id, j.JobKey, j.Name, j.EventType, j.TargetChannelsCsv, j.CronOrIntervalLabel,
        j.IntervalMinutes, j.NextRunAtUtc, j.LastRunAtUtc, j.LastRunSummary, j.TemplateCode,
        j.Status, j.IsRecurring, j.ExecutionCount);

    private sealed record AutomationPayload(string? Subject, string? Body);
}
