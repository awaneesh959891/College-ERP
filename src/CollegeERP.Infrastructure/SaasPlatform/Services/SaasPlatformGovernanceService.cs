using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.SaasPlatform.Abstractions;
using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.SaasPlatform.Services;

internal sealed class SaasPlatformGovernanceService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    ITenantDataExportService dataExportService,
    ITenantCacheService cacheService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ISaasPlatformGovernanceService
{
    public async Task<MaintenanceStatusDto> GetMaintenanceStatusAsync(CancellationToken cancellationToken = default)
    {
        var cfg = await dbContext.PlatformMaintenanceConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken)
            ?? PlatformMaintenanceConfiguration.CreateDefault();

        return MapMaintenanceDto(cfg, dateTimeProvider.UtcNow);
    }

    public async Task<MaintenanceStatusDto> UpdateMaintenanceStatusAsync(
        UpdateMaintenanceModeRequest request,
        CancellationToken cancellationToken = default)
    {
        var cfg = await dbContext.PlatformMaintenanceConfigurations.FirstOrDefaultAsync(cancellationToken);
        if (cfg is null)
        {
            cfg = PlatformMaintenanceConfiguration.CreateDefault();
            dbContext.PlatformMaintenanceConfigurations.Add(cfg);
        }

        var actor = currentUserService.Email ?? "superadmin";
        cfg.Update(
            request.IsEnabled,
            request.Title,
            request.Message,
            request.ScheduledStartUtc,
            request.ScheduledEndUtc,
            request.AllowPlatformAdmins,
            request.AllowedIpAddressesCsv,
            actor);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.maintenance.updated", nameof(PlatformMaintenanceConfiguration), cfg.Id.ToString(),
            new { cfg.IsEnabled, cfg.Title }, null, cancellationToken: cancellationToken);

        return MapMaintenanceDto(cfg, dateTimeProvider.UtcNow);
    }

    public async Task<IReadOnlyList<PlatformAnnouncementDto>> GetAllAnnouncementsAsync(CancellationToken cancellationToken = default)
    {
        var list = await dbContext.PlatformAnnouncements.AsNoTracking()
            .OrderByDescending(a => a.StartsAtUtc)
            .ToListAsync(cancellationToken);

        return list.Select(MapAnnouncementDto).ToArray();
    }

    public async Task<IReadOnlyList<PlatformAnnouncementDto>> GetActiveAnnouncementsForCurrentTenantAsync(CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;
        string? planCode = null;
        if (currentTenantService.TenantId.HasValue)
        {
            var tid = currentTenantService.TenantId.Value;
            var sub = await dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
                .Where(s => !s.IsDeleted && s.CollegeId == tid)
                .OrderByDescending(s => s.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            if (sub is not null)
            {
                planCode = await dbContext.SubscriptionPlans.AsNoTracking()
                    .Where(p => p.Id == sub.SubscriptionPlanId)
                    .Select(p => p.Code)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        var list = await dbContext.PlatformAnnouncements.AsNoTracking()
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.StartsAtUtc)
            .ToListAsync(cancellationToken);

        return list.Where(a => a.IsCurrentlyActive(now, planCode)).Select(MapAnnouncementDto).ToArray();
    }

    public async Task<PlatformAnnouncementDto> CreateAnnouncementAsync(
        UpsertPlatformAnnouncementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = PlatformAnnouncement.Create(
            request.Title, request.Message, request.Severity, request.TargetPlanCode,
            request.StartsAtUtc, request.EndsAtUtc, request.IsDismissible, request.IsActive,
            request.ActionLabel, request.ActionUrl);

        dbContext.PlatformAnnouncements.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.announcement.created", nameof(PlatformAnnouncement), entity.Id.ToString(),
            new { entity.Title, entity.Severity }, null, cancellationToken: cancellationToken);

        return MapAnnouncementDto(entity);
    }

    public async Task<PlatformAnnouncementDto> UpdateAnnouncementAsync(
        Guid id,
        UpsertPlatformAnnouncementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.PlatformAnnouncements.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PlatformAnnouncement), id);

        entity.Update(
            request.Title, request.Message, request.Severity, request.TargetPlanCode,
            request.StartsAtUtc, request.EndsAtUtc, request.IsDismissible, request.IsActive,
            request.ActionLabel, request.ActionUrl);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAnnouncementDto(entity);
    }

    public async Task DeleteAnnouncementAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.PlatformAnnouncements.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(PlatformAnnouncement), id);

        dbContext.PlatformAnnouncements.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlatformFeatureFlagDto>> GetFeatureFlagsAsync(CancellationToken cancellationToken = default)
    {
        var list = await dbContext.PlatformFeatureFlags.AsNoTracking()
            .OrderBy(f => f.Category)
            .ThenBy(f => f.Key)
            .ToListAsync(cancellationToken);

        return list.Select(MapFlagDto).ToArray();
    }

    public async Task<PlatformFeatureFlagDto> UpsertFeatureFlagAsync(
        UpsertPlatformFeatureFlagRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedKey = request.Key.Trim().ToLowerInvariant();
        var flag = await dbContext.PlatformFeatureFlags.FirstOrDefaultAsync(f => f.Key == normalizedKey, cancellationToken);
        if (flag is null)
        {
            flag = PlatformFeatureFlag.Create(
                normalizedKey, request.Name, request.Description, request.Category,
                request.IsEnabledGlobally, request.RolloutPercentage,
                request.AllowedPlanCodesCsv, request.AllowedTenantIdsCsv, request.BlockedTenantIdsCsv);
            dbContext.PlatformFeatureFlags.Add(flag);
        }
        else
        {
            flag.Update(
                request.Name, request.Description, request.Category,
                request.IsEnabledGlobally, request.RolloutPercentage,
                request.AllowedPlanCodesCsv, request.AllowedTenantIdsCsv, request.BlockedTenantIdsCsv);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("saas.feature_flag.upserted", nameof(PlatformFeatureFlag), flag.Id.ToString(),
            new { flag.Key, flag.IsEnabledGlobally, flag.RolloutPercentage }, null, cancellationToken: cancellationToken);

        return MapFlagDto(flag);
    }

    public async Task<FeatureFlagEvaluationDto> EvaluateFeatureFlagAsync(
        string flagKey,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        var normalizedKey = flagKey.Trim().ToLowerInvariant();

        var flag = await dbContext.PlatformFeatureFlags.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Key == normalizedKey, cancellationToken)
            ?? throw new NotFoundException(nameof(PlatformFeatureFlag), normalizedKey);

        var planCode = await dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            .Where(s => !s.IsDeleted && s.CollegeId == tenantId)
            .Join(dbContext.SubscriptionPlans.AsNoTracking(), s => s.SubscriptionPlanId, p => p.Id, (s, p) => p.Code)
            .FirstOrDefaultAsync(cancellationToken);

        return new FeatureFlagEvaluationDto(flag.Key, tenantId, planCode, flag.EvaluateForTenant(tenantId, planCode));
    }

    public async Task<PlatformAuditDashboardDto> GetPlatformAuditDashboardAsync(
        Guid? collegeId,
        string? search,
        int days = 30,
        CancellationToken cancellationToken = default)
    {
        var since = dateTimeProvider.UtcNow.AddDays(-Math.Clamp(days, 1, 365));
        var colleges = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var auditQuery = dbContext.AuditLogs.AsNoTracking().Where(a => a.OccurredAtUtc >= since);
        if (collegeId.HasValue) auditQuery = auditQuery.Where(a => a.TenantId == collegeId.Value);

        var auditLogs = await auditQuery
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(250)
            .ToListAsync(cancellationToken);

        var loginsQuery = dbContext.LoginHistory.IgnoreQueryFilters().AsNoTracking().Where(l => l.OccurredAtUtc >= since);
        if (collegeId.HasValue) loginsQuery = loginsQuery.Where(l => l.TenantId == collegeId.Value);

        var logins = await loginsQuery
            .OrderByDescending(l => l.OccurredAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        var events = auditLogs.Select(a => new PlatformAuditEventDto(
                a.Id,
                "AuditTrail",
                a.TenantId,
                a.TenantId.HasValue && colleges.TryGetValue(a.TenantId.Value, out var auditColName) ? auditColName : "Platform",
                a.Action,
                a.EntityName,
                a.EntityId,
                a.ActorId,
                true,
                a.OccurredAtUtc,
                a.MetadataJson))
            .Concat(logins.Select(l => new PlatformAuditEventDto(
                l.Id,
                "AuthLogin",
                l.TenantId,
                l.TenantId.HasValue && colleges.TryGetValue(l.TenantId.Value, out var loginColName) ? loginColName : "Platform",
                l.Succeeded ? "auth.login.succeeded" : "auth.login.failed",
                "UserSession",
                l.UserId?.ToString(),
                l.Email,
                l.Succeeded,
                l.OccurredAtUtc,
                l.FailureReason)))
            .OrderByDescending(e => e.OccurredAtUtc)
            .ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            events = events.Where(e =>
                e.Action.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.ActorEmail.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.TenantName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (e.ResourceType ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var topActions = events
            .GroupBy(e => e.Action)
            .OrderByDescending(g => g.Count())
            .Take(8)
            .Select(g => new AuditSummaryMetricDto(g.Key, g.Count()))
            .ToArray();

        var byTenant = events
            .GroupBy(e => e.TenantName)
            .OrderByDescending(g => g.Count())
            .Take(8)
            .Select(g => new AuditSummaryMetricDto(g.Key, g.Count()))
            .ToArray();

        var activeColleges = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(c => !c.IsDeleted && c.Status == CollegeStatus.Active, cancellationToken);

        var openTickets = await dbContext.SaasSupportTickets.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(t => !t.IsDeleted && t.Status != SaasTicketStatus.Resolved && t.Status != SaasTicketStatus.Closed, cancellationToken);

        return new PlatformAuditDashboardDto(
            events.Count,
            events.Count(e => !e.Succeeded || e.Action.Contains("failed", StringComparison.OrdinalIgnoreCase)),
            activeColleges,
            openTickets,
            topActions,
            byTenant,
            events.Take(80).ToArray());
    }

    public async Task<IReadOnlyList<SaasSupportTicketDto>> GetSupportTicketsAsync(
        Guid? collegeId,
        SaasTicketStatus? status,
        CancellationToken cancellationToken = default)
    {
        var isSupportStaff = currentUserService.HasPermission(Permissions.SaasPlatform.SupportManage)
                             && currentTenantService.IsPlatformScope;

        var colleges = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        IQueryable<SaasSupportTicket> query;
        if (isSupportStaff)
        {
            query = dbContext.SaasSupportTickets.IgnoreQueryFilters().AsNoTracking().Where(t => !t.IsDeleted);
            if (collegeId.HasValue) query = query.Where(t => t.TenantId == collegeId.Value);
        }
        else
        {
            var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
            query = dbContext.SaasSupportTickets.IgnoreQueryFilters().AsNoTracking()
                .Where(t => !t.IsDeleted && t.TenantId == tenantId);
        }

        if (status.HasValue) query = query.Where(t => t.Status == status.Value);

        var list = await query.OrderByDescending(t => t.CreatedAtUtc).Take(200).ToListAsync(cancellationToken);
        return list.Select(t => MapTicketDto(t, colleges.GetValueOrDefault(t.TenantId, "College"))).ToArray();
    }

    public async Task<SaasSupportTicketDetailDto> GetSupportTicketDetailAsync(
        Guid ticketId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var isSupportStaff = currentUserService.HasPermission(Permissions.SaasPlatform.SupportManage);
        var ticket = await ResolveTicketForAccessAsync(ticketId, collegeId, cancellationToken);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == ticket.TenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        var msgsQuery = dbContext.SaasSupportTicketMessages.IgnoreQueryFilters().AsNoTracking()
            .Where(m => !m.IsDeleted && m.SupportTicketId == ticket.Id);
        if (!isSupportStaff)
        {
            msgsQuery = msgsQuery.Where(m => !m.IsInternalNote);
        }

        var msgs = await msgsQuery.OrderBy(m => m.CreatedAtUtc).ToListAsync(cancellationToken);
        return new SaasSupportTicketDetailDto(
            MapTicketDto(ticket, collegeName),
            msgs.Select(MapMessageDto).ToArray());
    }

    public async Task<SaasSupportTicketDetailDto> CreateSupportTicketAsync(
        CreateSaasTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var count = await dbContext.SaasSupportTickets.IgnoreQueryFilters().CountAsync(cancellationToken) + 1;
        var ticketNo = $"TKT-{now:yyyyMM}-{count:D4}";
        var actor = currentUserService.Email ?? "tenant-user";

        var ticket = SaasSupportTicket.Create(tenantId, ticketNo, request.Subject, request.Category, request.Priority, actor, now);
        var msg = SaasSupportTicketMessage.Create(tenantId, ticket.Id, actor, "Tenant", request.InitialMessage, false);

        dbContext.SaasSupportTickets.Add(ticket);
        dbContext.SaasSupportTicketMessages.Add(msg);
        await dbContext.SaveChangesAsync(cancellationToken);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        return new SaasSupportTicketDetailDto(MapTicketDto(ticket, collegeName), [MapMessageDto(msg)]);
    }

    public async Task<SaasSupportTicketDetailDto> AddTicketMessageAsync(
        Guid ticketId,
        AddTicketMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var isSupportStaff = currentUserService.HasPermission(Permissions.SaasPlatform.SupportManage);
        if (request.IsInternalNote && !isSupportStaff)
        {
            throw new ForbiddenAccessException("Only platform support staff may post internal engineering notes.");
        }

        var ticket = await ResolveTicketForAccessAsync(ticketId, request.CollegeId, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(ticket.TenantId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "user";
        if (isSupportStaff) ticket.RecordStaffReply(now);

        var msg = SaasSupportTicketMessage.Create(
            ticket.TenantId,
            ticket.Id,
            actor,
            isSupportStaff ? "PlatformSupport" : "Tenant",
            request.Body,
            request.IsInternalNote);

        dbContext.SaasSupportTicketMessages.Add(msg);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetSupportTicketDetailAsync(ticket.Id, ticket.TenantId, cancellationToken);
    }

    public async Task<SaasSupportTicketDto> UpdateTicketStatusAsync(
        Guid ticketId,
        UpdateTicketStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.SaasSupportTickets.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => !t.IsDeleted && t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException(nameof(SaasSupportTicket), ticketId);

        using var _ = resolver.BeginScopeIfPlatform(ticket.TenantId);
        ticket.UpdateStatus(request.Status, request.AssignedToEmail, dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == ticket.TenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        return MapTicketDto(ticket, collegeName);
    }

    public async Task<IReadOnlyList<TenantOffboardingRequestDto>> GetOffboardingRequestsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var isPlatformAdmin = currentUserService.HasPermission(Permissions.SaasPlatform.PlatformManage)
                              && currentTenantService.IsPlatformScope;
        var colleges = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        IQueryable<TenantOffboardingRequest> query;
        if (isPlatformAdmin)
        {
            query = dbContext.TenantOffboardingRequests.IgnoreQueryFilters().AsNoTracking().Where(o => !o.IsDeleted);
            if (collegeId.HasValue) query = query.Where(o => o.TenantId == collegeId.Value);
        }
        else
        {
            var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
            query = dbContext.TenantOffboardingRequests.IgnoreQueryFilters().AsNoTracking()
                .Where(o => !o.IsDeleted && o.TenantId == tenantId);
        }

        var list = await query.OrderByDescending(o => o.CreatedAtUtc).ToListAsync(cancellationToken);
        return list.Select(o => MapOffboardingDto(o, colleges.GetValueOrDefault(o.TenantId, "College"))).ToArray();
    }

    public async Task<TenantOffboardingRequestDto> CreateOffboardingRequestAsync(
        CreateOffboardingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var entity = TenantOffboardingRequest.Create(
            tenantId,
            request.Reason,
            currentUserService.Email ?? "admin",
            now.AddDays(request.GracePeriodDays));

        dbContext.TenantOffboardingRequests.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("saas.offboarding.requested", nameof(TenantOffboardingRequest), entity.Id.ToString(),
            new { entity.Reason, entity.ScheduledDeletionUtc }, tenantId, cancellationToken: cancellationToken);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        return MapOffboardingDto(entity, collegeName);
    }

    public async Task<TenantOffboardingRequestDto> ExecuteOffboardingAsync(
        Guid requestId,
        ExecuteOffboardingRequest request,
        CancellationToken cancellationToken = default)
    {
        var req = await dbContext.TenantOffboardingRequests.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => !o.IsDeleted && o.Id == requestId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantOffboardingRequest), requestId);

        var now = dateTimeProvider.UtcNow;
        using var _ = resolver.BeginScopeIfPlatform(req.TenantId);

        // 1. Trigger compliant tenant data export archive
        var export = await dataExportService.RequestExportAsync(req.TenantId, new CreateTenantDataExportRequest("all"), cancellationToken);

        // 2. Cancel active subscription(s)
        var subs = await dbContext.CollegeSubscriptions.IgnoreQueryFilters()
            .Where(s => !s.IsDeleted && s.CollegeId == req.TenantId && s.Status != SubscriptionStatus.Cancelled)
            .ToListAsync(cancellationToken);
        foreach (var s in subs) s.Cancel(now, "Tenant offboarded.");

        // 3. Revoke active API keys & disable webhooks
        var keys = await dbContext.TenantApiKeys.IgnoreQueryFilters()
            .Where(k => !k.IsDeleted && k.TenantId == req.TenantId && !k.IsRevoked)
            .ToListAsync(cancellationToken);
        foreach (var k in keys) k.Revoke("Tenant offboarded.", now);

        var hooks = await dbContext.TenantWebhookSubscriptions.IgnoreQueryFilters()
            .Where(w => !w.IsDeleted && w.TenantId == req.TenantId && w.IsActive)
            .ToListAsync(cancellationToken);
        foreach (var h in hooks) h.Disable();

        // 4. Deactivate College record
        var college = await dbContext.Colleges.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == req.TenantId, cancellationToken);
        college?.Deactivate();

        req.MarkCompleted(
            export.Id,
            subs.Count > 0,
            true,
            true,
            currentUserService.Email ?? "superadmin",
            now,
            request.Notes);

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(req.TenantId, "effective-features", cancellationToken);

        await auditLogger.LogAsync("saas.offboarding.executed", nameof(TenantOffboardingRequest), req.Id.ToString(),
            new { req.TenantId, export.Id, KeysRevoked = keys.Count, WebhooksDisabled = hooks.Count },
            req.TenantId, cancellationToken: cancellationToken);

        return MapOffboardingDto(req, college?.Name ?? "College");
    }

    public async Task<TenantOffboardingRequestDto> CancelOffboardingAsync(
        Guid requestId,
        ExecuteOffboardingRequest request,
        CancellationToken cancellationToken = default)
    {
        var req = await dbContext.TenantOffboardingRequests.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => !o.IsDeleted && o.Id == requestId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantOffboardingRequest), requestId);

        if (!currentUserService.HasPermission(Permissions.SaasPlatform.PlatformManage))
        {
            var tenantId = await resolver.ResolveTargetTenantIdAsync(req.TenantId, true, cancellationToken);
            if (tenantId != req.TenantId) throw new ForbiddenAccessException("Cross-tenant access denied.");
        }

        req.Cancel(currentUserService.Email ?? "admin", request.Notes);
        await dbContext.SaveChangesAsync(cancellationToken);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == req.TenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        return MapOffboardingDto(req, collegeName);
    }

    private async Task<SaasSupportTicket> ResolveTicketForAccessAsync(
        Guid ticketId,
        Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var ticket = await dbContext.SaasSupportTickets.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => !t.IsDeleted && t.Id == ticketId, cancellationToken)
            ?? throw new NotFoundException(nameof(SaasSupportTicket), ticketId);

        if (currentUserService.HasPermission(Permissions.SaasPlatform.SupportManage) && currentTenantService.IsPlatformScope)
        {
            return ticket;
        }

        var callerTenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        if (ticket.TenantId != callerTenantId)
        {
            throw new ForbiddenAccessException("Support ticket does not belong to your tenant.");
        }

        return ticket;
    }

    private static MaintenanceStatusDto MapMaintenanceDto(PlatformMaintenanceConfiguration c, DateTimeOffset now) => new(
        c.IsEnabled, c.Title, c.Message, c.ScheduledStartUtc, c.ScheduledEndUtc,
        c.AllowPlatformAdmins, c.AllowedIpAddressesCsv, c.IsActiveAt(now), c.UpdatedByEmail, c.UpdatedAtUtc ?? c.CreatedAtUtc);

    private static PlatformAnnouncementDto MapAnnouncementDto(PlatformAnnouncement a) => new(
        a.Id, a.Title, a.Message, a.Severity, a.TargetPlanCode, a.StartsAtUtc, a.EndsAtUtc,
        a.IsDismissible, a.IsActive, a.ActionLabel, a.ActionUrl);

    private static PlatformFeatureFlagDto MapFlagDto(PlatformFeatureFlag f) => new(
        f.Id, f.Key, f.Name, f.Description, f.Category, f.IsEnabledGlobally,
        f.RolloutPercentage, f.AllowedPlanCodesCsv, f.AllowedTenantIdsCsv, f.BlockedTenantIdsCsv);

    private static SaasSupportTicketDto MapTicketDto(SaasSupportTicket t, string collegeName) => new(
        t.Id, t.TenantId, collegeName, t.TicketNumber, t.Subject, t.Category, t.Priority, t.Status,
        t.CreatedByEmail, t.AssignedToEmail, t.SlaDueAtUtc, t.FirstResponseAtUtc, t.ResolvedAtUtc, t.CreatedAtUtc);

    private static SaasSupportTicketMessageDto MapMessageDto(SaasSupportTicketMessage m) => new(
        m.Id, m.SupportTicketId, m.AuthorEmail, m.AuthorRole, m.Body, m.IsInternalNote, m.CreatedAtUtc);

    private static TenantOffboardingRequestDto MapOffboardingDto(TenantOffboardingRequest o, string collegeName) => new(
        o.Id, o.TenantId, collegeName, o.Reason, o.RequestedByEmail, o.Status, o.ScheduledDeletionUtc,
        o.FinalDataExportId, o.SubscriptionCancelled, o.ApiKeysRevoked, o.WebhooksDisabled,
        o.CompletedAtUtc, o.CompletedBy, o.Notes);
}
