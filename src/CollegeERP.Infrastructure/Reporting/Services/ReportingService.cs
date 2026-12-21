using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Notifications.Abstractions;
using CollegeERP.Application.Notifications.Dtos;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Exams;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Finance;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Platform;
using CollegeERP.Domain.Reporting;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Reporting.Services;

internal sealed class ReportingService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ITenantFileStorageService fileStorage,
    IReportDocumentGenerator documentGenerator,
    IDateTimeProvider dateTimeProvider,
    INotificationService notificationService,
    ISecurityAuditLogger auditLogger) : IReportingService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly string[] ChartPalette =
    [
        "#2563eb", "#10b981", "#f59e0b", "#8b5cf6", "#ef4444", "#06b6d4", "#ec4899", "#84cc16"
    ];

    public async Task<RoleDashboardDto> GetRoleDashboardAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Id == tenantId && !c.IsDeleted)
            .Select(c => c.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "College";

        var (persona, allowedCategories) = ResolveRolePersonaAndCategories();
        var highlights = new List<RoleCategoryHighlightDto>();

        var studentCount = await dbContext.Students.AsNoTracking().CountAsync(s => s.TenantId == tenantId, cancellationToken);
        var avgAttendance = studentCount > 0
            ? Math.Round(await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).AverageAsync(s => s.AttendancePercentage, cancellationToken), 1)
            : 100m;
        var admissionCount = await dbContext.AdmissionApplications.AsNoTracking().CountAsync(a => a.TenantId == tenantId, cancellationToken);
        var verifiedPaid = await dbContext.FinancePayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && (p.Status == PaymentStatus.Captured || p.Status == PaymentStatus.Verified))
            .Select(p => (decimal?)(p.Amount - p.RefundedAmount))
            .SumAsync(cancellationToken) ?? 0m;
        var totalDue = await dbContext.FeeInvoices.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Voided)
            .Select(i => (decimal?)(i.GrandTotal - (i.PaidAmount - i.RefundedAmount)))
            .SumAsync(cancellationToken) ?? 0m;
        totalDue = Math.Max(0m, totalDue);

        var headlineKpis = new List<ReportKpiDto>
        {
            new("Active Students", studentCount.ToString(), $"{avgAttendance}% avg attendance", "info"),
            new("Admissions Pipeline", admissionCount.ToString(), "Applications across cycles", "neutral"),
            new("Fee Collected", $"${verifiedPaid:N2}", "Verified & captured payments", "success"),
            new("Outstanding Dues", $"${totalDue:N2}", "Uncollected invoice balances", totalDue > 0 ? "warning" : "success")
        };

        foreach (var cat in allowedCategories.Take(4))
        {
            var report = await BuildReportDataAsync(
                tenantId,
                new ReportFilterRequest(tenantId, cat, null, null, null, null, null, null, null, null, null),
                cancellationToken);
            var firstKpi = report.Kpis.FirstOrDefault();
            highlights.Add(new RoleCategoryHighlightDto(
                cat,
                report.Title,
                firstKpi?.Label ?? "Rows",
                firstKpi?.Value ?? report.TotalRows.ToString(),
                firstKpi?.Hint ?? report.Subtitle));
        }

        var recentRuns = await GetReportHistoryAsync(tenantId, null, 10, cancellationToken);

        return new RoleDashboardDto(persona, collegeName, allowedCategories, headlineKpis, highlights, recentRuns);
    }

    public async Task<ReportDataResultDto> QueryReportAsync(
        ReportFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await BuildReportDataAsync(tenantId, request, cancellationToken);
    }

    public async Task<IReadOnlyList<ReportExecutionRecordDto>> GetReportHistoryAsync(
        Guid? collegeId,
        ReportCategory? category,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.ReportExecutions.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (category.HasValue) query = query.Where(r => r.Category == category.Value);

        var rows = await query.OrderByDescending(r => r.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 300))
            .ToListAsync(cancellationToken);

        return rows.Select(MapExecutionDto).ToList();
    }

    public async Task<ReportExecutionRecordDto> CreateAndRunReportAsync(
        GenerateReportRunRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var reportCode = $"RPT-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var filters = new ReportFilterRequest(
            tenantId, request.Category, request.FromDateUtc, request.ToDateUtc, null, null,
            request.StatusFilter, request.SearchText, request.GroupBy, request.DrillDownDimension, request.DrillDownValue);

        var title = string.IsNullOrWhiteSpace(request.Title)
            ? $"{request.Category} Report ({request.Format})"
            : request.Title.Trim();

        var record = ReportExecutionRecord.Create(
            tenantId,
            reportCode,
            title,
            request.Category,
            request.Format,
            request.RunInBackground,
            scheduledReportId: null,
            JsonSerializer.Serialize(filters, JsonOptions),
            request.FromDateUtc,
            request.ToDateUtc,
            ParseCurrentUserGuid() ?? Guid.Empty,
            currentUserService.Email ?? "System");

        dbContext.ReportExecutions.Add(record);
        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            tenantId,
            "reporting.run.requested",
            JsonSerializer.Serialize(new { record.Id, record.ReportCode, record.Category, record.Format, record.IsBackgroundJob }, JsonOptions),
            now));

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!request.RunInBackground)
        {
            await ExecuteSingleReportRunAsync(tenantId, record, filters, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await auditLogger.LogAsync("reporting.run_created", nameof(ReportExecutionRecord), record.Id.ToString(),
            new { record.ReportCode, record.Category, record.Format, record.IsBackgroundJob, record.Status }, tenantId, cancellationToken: cancellationToken);

        return MapExecutionDto(record);
    }

    public async Task<ReportBinaryResultDto> DownloadReportAsync(
        Guid runId,
        Guid? collegeId,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var record = await dbContext.ReportExecutions
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == runId, cancellationToken)
            ?? throw new NotFoundException(nameof(ReportExecutionRecord), runId);

        if (record.Status != ReportRunStatus.Completed || string.IsNullOrWhiteSpace(record.StorageKey))
        {
            throw new ConflictException($"Report '{record.ReportCode}' is in status '{record.Status}' and not ready for download.");
        }

        var file = await fileStorage.OpenReadAsync(tenantId, record.StorageKey, cancellationToken);
        using var ms = new MemoryStream();
        await using (file.Content)
        {
            await file.Content.CopyToAsync(ms, cancellationToken);
        }

        var now = dateTimeProvider.UtcNow;
        var actorEmail = currentUserService.Email ?? "User";
        record.RecordDownload(actorEmail, now);

        var log = ReportDownloadLog.Create(
            tenantId, record.Id, record.ReportCode, record.Category, record.Format,
            ParseCurrentUserGuid() ?? Guid.Empty, actorEmail, now, ipAddress, userAgent);
        dbContext.ReportDownloadLogs.Add(log);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("reporting.downloaded", nameof(ReportExecutionRecord), record.Id.ToString(),
            new { record.ReportCode, record.DownloadCount }, tenantId, cancellationToken: cancellationToken);

        return new ReportBinaryResultDto(
            record.FileName ?? file.FileName,
            record.ContentType ?? file.ContentType,
            ms.ToArray());
    }

    public async Task<IReadOnlyList<ReportDownloadLogDto>> GetDownloadLogsAsync(
        Guid? collegeId,
        Guid? runId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.ReportDownloadLogs.AsNoTracking().Where(d => d.TenantId == tenantId);
        if (runId.HasValue) query = query.Where(d => d.ReportExecutionRecordId == runId.Value);

        var rows = await query.OrderByDescending(d => d.DownloadedAtUtc).Take(200).ToListAsync(cancellationToken);
        return rows.Select(d => new ReportDownloadLogDto(
            d.Id, d.ReportExecutionRecordId, d.ReportCode, d.Category, d.Format, d.DownloadedByEmail, d.DownloadedAtUtc, d.IpAddress))
            .ToList();
    }

    public async Task<IReadOnlyList<ScheduledReportDto>> GetScheduledReportsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.ScheduledReports.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(MapScheduleDto).ToList();
    }

    public async Task<ScheduledReportDto> UpsertScheduledReportAsync(
        UpsertScheduledReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var normCode = request.Code.Trim().ToUpperInvariant();
        var filters = new ReportFilterRequest(
            tenantId, request.Category, request.FromDateUtc, request.ToDateUtc, null, null,
            request.StatusFilter, request.SearchText, null, null, null);
        var filtersJson = JsonSerializer.Serialize(filters, JsonOptions);
        var nextRun = request.NextRunAtUtc ?? dateTimeProvider.UtcNow.AddDays(1);
        var label = string.IsNullOrWhiteSpace(request.ScheduleLabel) ? request.Frequency.ToString() : request.ScheduleLabel!;

        var existing = await dbContext.ScheduledReports
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Code == normCode, cancellationToken);

        if (existing is null)
        {
            existing = ScheduledReportDefinition.Create(
                tenantId, normCode, request.Name, request.Category, request.Format, request.Frequency,
                label, filtersJson, request.RecipientsCsv, nextRun, currentUserService.Email ?? "Admin");
            existing.SetActive(request.IsActive);
            dbContext.ScheduledReports.Add(existing);
        }
        else
        {
            existing.Update(request.Name, request.Category, request.Format, request.Frequency,
                label, filtersJson, request.RecipientsCsv, request.IsActive);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("reporting.schedule_saved", nameof(ScheduledReportDefinition), existing.Id.ToString(),
            new { existing.Code, existing.Category, existing.Frequency }, tenantId, cancellationToken: cancellationToken);

        return MapScheduleDto(existing);
    }

    public async Task<ScheduledReportDto> ToggleScheduledReportAsync(
        Guid scheduleId,
        Guid? collegeId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sched = await dbContext.ScheduledReports
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == scheduleId, cancellationToken)
            ?? throw new NotFoundException(nameof(ScheduledReportDefinition), scheduleId);

        sched.SetActive(isActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapScheduleDto(sched);
    }

    public async Task<ReportExecutionRecordDto> RunScheduledReportNowAsync(
        Guid scheduleId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var sched = await dbContext.ScheduledReports
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == scheduleId, cancellationToken)
            ?? throw new NotFoundException(nameof(ScheduledReportDefinition), scheduleId);

        var record = await ExecuteScheduledDefinitionAsync(tenantId, sched, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapExecutionDto(record);
    }

    public async Task<ReportQueueProcessSummaryDto> ProcessPendingReportQueueAsync(
        Guid? collegeId,
        int batchSize = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var now = dateTimeProvider.UtcNow;
        var bounded = Math.Clamp(batchSize, 1, 200);

        var queuedRuns = await dbContext.ReportExecutions
            .Where(r => r.TenantId == tenantId && r.Status == ReportRunStatus.Queued)
            .OrderBy(r => r.CreatedAtUtc)
            .Take(bounded)
            .ToListAsync(cancellationToken);

        var processedCount = 0;
        var failedCount = 0;

        foreach (var run in queuedRuns)
        {
            ReportFilterRequest filters;
            try
            {
                filters = JsonSerializer.Deserialize<ReportFilterRequest>(run.FiltersJson, JsonOptions)
                          ?? new ReportFilterRequest(tenantId, run.Category, run.FromDateUtc, run.ToDateUtc, null, null, null, null, null, null, null);
            }
            catch
            {
                filters = new ReportFilterRequest(tenantId, run.Category, run.FromDateUtc, run.ToDateUtc, null, null, null, null, null, null, null);
            }

            await ExecuteSingleReportRunAsync(tenantId, run, filters, cancellationToken);
            if (run.Status == ReportRunStatus.Completed) processedCount++;
            else failedCount++;
        }

        var dueSchedules = await dbContext.ScheduledReports
            .Where(s => s.TenantId == tenantId && s.IsActive && s.NextRunAtUtc <= now)
            .OrderBy(s => s.NextRunAtUtc)
            .Take(bounded)
            .ToListAsync(cancellationToken);

        var schedulesExecuted = 0;
        foreach (var sched in dueSchedules)
        {
            var run = await ExecuteScheduledDefinitionAsync(tenantId, sched, cancellationToken);
            if (run.Status == ReportRunStatus.Completed) schedulesExecuted++;
            else failedCount++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new ReportQueueProcessSummaryDto(processedCount, schedulesExecuted, failedCount);
    }

    private async Task<ReportExecutionRecord> ExecuteScheduledDefinitionAsync(
        Guid tenantId,
        ScheduledReportDefinition sched,
        CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var reportCode = $"SCH-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        ReportFilterRequest filters;
        try
        {
            filters = JsonSerializer.Deserialize<ReportFilterRequest>(sched.FiltersJson, JsonOptions)
                      ?? new ReportFilterRequest(tenantId, sched.Category, null, null, null, null, null, null, null, null, null);
        }
        catch
        {
            filters = new ReportFilterRequest(tenantId, sched.Category, null, null, null, null, null, null, null, null, null);
        }

        var record = ReportExecutionRecord.Create(
            tenantId, reportCode, $"{sched.Name} (Scheduled)", sched.Category, sched.Format,
            true, sched.Id, sched.FiltersJson, filters.FromDateUtc, filters.ToDateUtc,
            ParseCurrentUserGuid() ?? Guid.Empty, sched.CreatedByEmail);

        dbContext.ReportExecutions.Add(record);
        await ExecuteSingleReportRunAsync(tenantId, record, filters, cancellationToken);
        sched.MarkExecuted(record.Id, now);

        if (record.Status == ReportRunStatus.Completed)
        {
            await notificationService.DispatchAsync(new DispatchNotificationRequest(
                tenantId, $"SCH-RPT-{record.Id:N}", NotificationEventType.CollegeAnnouncement,
                NotificationChannel.InApp, NotificationPriority.Normal,
                null, sched.RecipientsCsv.Split(',')[0].Trim(), "Report Subscriber",
                null, $"Scheduled Report Ready: {sched.Name}",
                $"Generated {record.RowCount} row(s) in {sched.Format} format ({record.ReportCode}).",
                "/reporting/analytics", null, null, true), cancellationToken);
        }

        return record;
    }

    private async Task ExecuteSingleReportRunAsync(
        Guid tenantId,
        ReportExecutionRecord record,
        ReportFilterRequest filters,
        CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        record.MarkProcessing(now);

        try
        {
            var collegeName = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.Id == tenantId && !c.IsDeleted)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? "College";

            var data = await BuildReportDataAsync(tenantId, filters, cancellationToken);

            var (bytes, ext, contentType) = record.Format switch
            {
                ReportExportFormat.Pdf => (documentGenerator.GeneratePdf(data, collegeName), "pdf", "application/pdf"),
                ReportExportFormat.Excel => (documentGenerator.GenerateExcel(data, collegeName), "xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
                _ => (documentGenerator.GenerateCsv(data), "csv", "text/csv")
            };

            var fileName = $"{record.ReportCode.ToLowerInvariant()}_{record.Category.ToString().ToLowerInvariant()}.{ext}";
            await using var ms = new MemoryStream(bytes);
            var stored = await fileStorage.SaveAsync(tenantId, "reports", fileName, contentType, ms, cancellationToken);

            var summaryJson = JsonSerializer.Serialize(data.Kpis, JsonOptions);
            record.MarkCompleted(data.TotalRows, summaryJson, stored.StorageKey, fileName, contentType, bytes.LongLength, dateTimeProvider.UtcNow);
        }
        catch (Exception ex)
        {
            record.MarkFailed(ex.Message, dateTimeProvider.UtcNow);
        }
    }

    private async Task<ReportDataResultDto> BuildReportDataAsync(
        Guid tenantId,
        ReportFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var summaryParts = new List<string>();
        if (filter.FromDateUtc.HasValue) summaryParts.Add($"From {filter.FromDateUtc:yyyy-MM-dd}");
        if (filter.ToDateUtc.HasValue) summaryParts.Add($"To {filter.ToDateUtc:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(filter.StatusFilter)) summaryParts.Add($"Status={filter.StatusFilter}");
        if (!string.IsNullOrWhiteSpace(filter.DrillDownDimension) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
        {
            summaryParts.Add($"DrillDown: {filter.DrillDownDimension}={filter.DrillDownValue}");
        }
        if (!string.IsNullOrWhiteSpace(filter.SearchText)) summaryParts.Add($"Search='{filter.SearchText}'");
        var filterSummary = summaryParts.Count == 0 ? "All records" : string.Join(" | ", summaryParts);

        switch (filter.Category)
        {
            case ReportCategory.Admissions:
            {
                var apps = await dbContext.AdmissionApplications.AsNoTracking()
                    .Where(a => a.TenantId == tenantId)
                    .ToListAsync(cancellationToken);

                if (filter.FromDateUtc.HasValue) apps = apps.Where(a => (a.SubmittedAtUtc ?? a.CreatedAtUtc) >= filter.FromDateUtc.Value).ToList();
                if (filter.ToDateUtc.HasValue) apps = apps.Where(a => (a.SubmittedAtUtc ?? a.CreatedAtUtc) <= filter.ToDateUtc.Value).ToList();
                if (!string.IsNullOrWhiteSpace(filter.StatusFilter)) apps = apps.Where(a => string.Equals(a.CurrentStage.ToString(), filter.StatusFilter, StringComparison.OrdinalIgnoreCase)).ToList();
                if (string.Equals(filter.DrillDownDimension, "Status", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    apps = apps.Where(a => string.Equals(a.CurrentStage.ToString(), filter.DrillDownValue, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
                if (!string.IsNullOrWhiteSpace(filter.SearchText))
                {
                    var q = filter.SearchText.Trim();
                    apps = apps.Where(a => a.ApplicationNumber.Contains(q, StringComparison.OrdinalIgnoreCase) || a.FirstName.Contains(q, StringComparison.OrdinalIgnoreCase) || a.LastName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var enrolled = apps.Count(a => a.CurrentStage == Domain.Admissions.AdmissionStage.Enrolled);
                var offered = apps.Count(a => a.CurrentStage == Domain.Admissions.AdmissionStage.OfferIssued || a.CurrentStage == Domain.Admissions.AdmissionStage.Approved || a.CurrentStage == Domain.Admissions.AdmissionStage.FeePaid);
                var groups = apps.GroupBy(a => a.CurrentStage.ToString()).Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()} apps", "Status", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.Admissions, "Admissions Funnel & Conversion Report", "Applicant intake, stage distribution & enrollment yield",
                    filterSummary, now, apps.Count,
                    [
                        new("Total Applications", apps.Count.ToString(), "Matching filters", "info"),
                        new("Offers Issued / Accepted", offered.ToString(), "Offer stage", "warning"),
                        new("Enrolled", enrolled.ToString(), apps.Count > 0 ? $"{Math.Round((decimal)enrolled / apps.Count * 100m, 1)}% conversion" : "0% conversion", "success")
                    ],
                    groups, groups,
                    ["Application #", "Applicant", "Course", "Category", "Status", "Submitted"],
                    apps.Take(200).Select(a => (IReadOnlyList<string>)[a.ApplicationNumber, $"{a.FirstName} {a.LastName}", courses.GetValueOrDefault(a.PreferredCourseId, "Program"), a.Category.ToString(), a.CurrentStage.ToString(), (a.SubmittedAtUtc ?? a.CreatedAtUtc).ToString("yyyy-MM-dd")]).ToList());
            }

            case ReportCategory.Enrollment:
            {
                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToListAsync(cancellationToken);
                var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
                if (filter.FromDateUtc.HasValue) students = students.Where(s => s.CreatedAtUtc >= filter.FromDateUtc.Value).ToList();
                if (filter.ToDateUtc.HasValue) students = students.Where(s => s.CreatedAtUtc <= filter.ToDateUtc.Value).ToList();
                if (!string.IsNullOrWhiteSpace(filter.StatusFilter)) students = students.Where(s => string.Equals(s.Status.ToString(), filter.StatusFilter, StringComparison.OrdinalIgnoreCase)).ToList();
                if (string.Equals(filter.DrillDownDimension, "Course", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    students = students.Where(s => string.Equals(courses.GetValueOrDefault(s.CourseId, "Program"), filter.DrillDownValue, StringComparison.OrdinalIgnoreCase)).ToList();
                }
                if (!string.IsNullOrWhiteSpace(filter.SearchText))
                {
                    var q = filter.SearchText.Trim();
                    students = students.Where(s => s.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) || s.StudentIdNumber.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var byCourse = students.GroupBy(s => courses.GetValueOrDefault(s.CourseId, "Program"))
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()} enrolled", "Course", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();
                var byStatus = students.GroupBy(s => s.Status.ToString())
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()}", "Status", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.Enrollment, "Student Enrollment Directory Report", "Active cohort headcount by program, year & status",
                    filterSummary, now, students.Count,
                    [
                        new("Total Enrolled", students.Count.ToString(), "Across courses", "info"),
                        new("Active Students", students.Count(s => s.Status == Domain.Students.StudentStatus.Active).ToString(), "Current standing", "success"),
                        new("Programs Represented", byCourse.Count.ToString(), "Distinct courses", "neutral")
                    ],
                    byCourse, byStatus,
                    ["Student ID", "Full Name", "Course", "Batch", "Status", "Admission Date"],
                    students.Take(200).Select(s => (IReadOnlyList<string>)[s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"), s.BatchLabel, s.Status.ToString(), s.AdmissionDate.ToString("yyyy-MM-dd")]).ToList());
            }

            case ReportCategory.Attendance:
            {
                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToListAsync(cancellationToken);
                var alerts = await dbContext.AttendanceShortageAlerts.AsNoTracking().CountAsync(a => a.TenantId == tenantId, cancellationToken);
                var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

                if (string.Equals(filter.DrillDownDimension, "Band", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    students = filter.DrillDownValue switch
                    {
                        "<75%" => students.Where(s => s.AttendancePercentage < 75m).ToList(),
                        "75-89%" => students.Where(s => s.AttendancePercentage >= 75m && s.AttendancePercentage < 90m).ToList(),
                        _ => students.Where(s => s.AttendancePercentage >= 90m).ToList()
                    };
                }

                var avg = students.Count > 0 ? Math.Round(students.Average(s => s.AttendancePercentage), 2) : 100m;
                var shortage = students.Count(s => s.AttendancePercentage < 75m);
                var bands = new List<ReportChartPointDto>
                {
                    new(">=90% Excellent", students.Count(s => s.AttendancePercentage >= 90m), "Healthy", "Band", ">=90%", ChartPalette[1]),
                    new("75-89% Satisfactory", students.Count(s => s.AttendancePercentage >= 75m && s.AttendancePercentage < 90m), "Standard", "Band", "75-89%", ChartPalette[0]),
                    new("<75% Shortage", shortage, "Action needed", "Band", "<75%", ChartPalette[4])
                };

                return new ReportDataResultDto(
                    ReportCategory.Attendance, "Attendance Compliance & Shortage Report", "Percentage bands, shortage alerts & student regularity",
                    filterSummary, now, students.Count,
                    [
                        new("Average Attendance", $"{avg}%", $"{students.Count} students", avg >= 75m ? "success" : "warning"),
                        new("Below 75% Threshold", shortage.ToString(), "Shortage risk", shortage > 0 ? "danger" : "success"),
                        new("Shortage Alerts Logged", alerts.ToString(), "Automated warnings", "info")
                    ],
                    bands, bands,
                    ["Student ID", "Student", "Course", "Attendance %", "Standing"],
                    students.OrderBy(s => s.AttendancePercentage).Take(200).Select(s => (IReadOnlyList<string>)[
                        s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"),
                        $"{s.AttendancePercentage:0.0}%", s.AttendancePercentage < 75m ? "Shortage" : "Eligible"
                    ]).ToList());
            }

            case ReportCategory.AcademicPerformance:
            {
                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToListAsync(cancellationToken);
                var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
                var avgGpa = students.Count > 0 ? Math.Round(students.Average(s => s.CumulativeGpa), 2) : 0m;
                var courseSeries = students.GroupBy(s => courses.GetValueOrDefault(s.CourseId, "Program"))
                    .Select((g, i) => new ReportChartPointDto(g.Key, Math.Round(g.Average(x => x.CumulativeGpa), 2), $"{g.Count()} students", "Course", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.AcademicPerformance, "Academic Performance & CGPA Report", "Cohort GPA benchmarks and earned credits",
                    filterSummary, now, students.Count,
                    [
                        new("Mean CGPA", avgGpa.ToString("0.00"), "Cohort average", "info"),
                        new("Dean List (>=3.50)", students.Count(s => s.CumulativeGpa >= 3.5m).ToString(), "High performers", "success"),
                        new("Total Credits Avg", (students.Count > 0 ? Math.Round(students.Average(s => s.TotalCreditsEarned), 1) : 0m).ToString(), "Credits earned", "neutral")
                    ],
                    courseSeries, courseSeries,
                    ["Student ID", "Name", "Course", "CGPA", "Credits Earned"],
                    students.OrderByDescending(s => s.CumulativeGpa).Take(200).Select(s => (IReadOnlyList<string>)[
                        s.StudentIdNumber, s.FullName, courses.GetValueOrDefault(s.CourseId, "Program"),
                        s.CumulativeGpa.ToString("0.00"), s.TotalCreditsEarned.ToString("0.#")
                    ]).ToList());
            }

            case ReportCategory.ExaminationResults:
            {
                var marks = await dbContext.StudentExamMarks.AsNoTracking().Where(m => m.TenantId == tenantId).ToListAsync(cancellationToken);
                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);
                var subjects = await dbContext.Subjects.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

                if (string.Equals(filter.DrillDownDimension, "Grade", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    marks = marks.Where(m => string.Equals(m.LetterGrade, filter.DrillDownValue, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var passed = marks.Count(m => m.Outcome == ResultOutcome.Pass);
                var gradeSeries = marks.GroupBy(m => m.LetterGrade)
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()} entries", "Grade", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.ExaminationResults, "Examination Results & Pass Rate Report", "Published marks, grade distribution & pass ratios",
                    filterSummary, now, marks.Count,
                    [
                        new("Result Entries", marks.Count.ToString(), "Evaluated scripts", "info"),
                        new("Pass Rate", marks.Count > 0 ? $"{Math.Round((decimal)passed / marks.Count * 100m, 1)}%" : "0%", $"{passed} passed", "success"),
                        new("Published Rows", marks.Count(m => m.Status == MarksEntryStatus.Published).ToString(), "Locked grades", "neutral")
                    ],
                    gradeSeries, gradeSeries,
                    ["Student", "Subject", "Total", "Max", "Grade", "Outcome", "Status"],
                    marks.Take(200).Select(m => (IReadOnlyList<string>)[
                        students.GetValueOrDefault(m.StudentId, "Student"), subjects.GetValueOrDefault(m.SubjectId, "Subject"),
                        m.TotalMarks.ToString("0.#"), m.MaxMarks.ToString("0.#"), m.LetterGrade, m.Outcome.ToString(), m.Status.ToString()
                    ]).ToList());
            }

            case ReportCategory.FeeCollection:
            {
                var payments = await dbContext.FinancePayments.AsNoTracking()
                    .Where(p => p.TenantId == tenantId && (p.Status == PaymentStatus.Captured || p.Status == PaymentStatus.Verified))
                    .ToListAsync(cancellationToken);

                if (filter.FromDateUtc.HasValue) payments = payments.Where(p => (p.PaidAtUtc ?? p.CreatedAtUtc) >= filter.FromDateUtc.Value).ToList();
                if (filter.ToDateUtc.HasValue) payments = payments.Where(p => (p.PaidAtUtc ?? p.CreatedAtUtc) <= filter.ToDateUtc.Value).ToList();
                if (string.Equals(filter.DrillDownDimension, "Channel", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    payments = payments.Where(p => string.Equals(p.Channel.ToString(), filter.DrillDownValue, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);
                var netTotal = payments.Sum(p => p.Amount - p.RefundedAmount);
                var byChannel = payments.GroupBy(p => p.Channel.ToString())
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Sum(x => x.Amount - x.RefundedAmount), $"{g.Count()} txns", "Channel", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.FeeCollection, "Fee Collection & Revenue Report", "Verified receipts grouped by payment channel",
                    filterSummary, now, payments.Count,
                    [
                        new("Net Collected", $"${netTotal:N2}", $"{payments.Count} receipts", "success"),
                        new("Refunded", $"${payments.Sum(p => p.RefundedAmount):N2}", "Processed refunds", "warning"),
                        new("Reconciled", payments.Count(p => p.ReconciliationStatus == ReconciliationStatus.Matched).ToString(), "Matched bank/gateway", "info")
                    ],
                    byChannel, byChannel,
                    ["Payment #", "Receipt #", "Student", "Channel", "Net Amount", "Paid At", "Status"],
                    payments.OrderByDescending(p => p.PaidAtUtc ?? p.CreatedAtUtc).Take(200).Select(p => (IReadOnlyList<string>)[
                        p.PaymentNumber, p.ReceiptNumber ?? "-", students.GetValueOrDefault(p.StudentId, "Student"),
                        p.Channel.ToString(), $"{p.CurrencyCode} {(p.Amount - p.RefundedAmount):N2}", (p.PaidAtUtc ?? p.CreatedAtUtc).ToString("yyyy-MM-dd"), p.Status.ToString()
                    ]).ToList());
            }

            case ReportCategory.OutstandingDues:
            {
                var invoices = await dbContext.FeeInvoices.AsNoTracking()
                    .Where(i => i.TenantId == tenantId && i.Status != InvoiceStatus.Voided && i.GrandTotal > (i.PaidAmount - i.RefundedAmount))
                    .ToListAsync(cancellationToken);

                if (string.Equals(filter.DrillDownDimension, "Status", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(filter.DrillDownValue))
                {
                    invoices = invoices.Where(i => string.Equals(i.Status.ToString(), filter.DrillDownValue, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);
                var totalBal = invoices.Sum(i => i.BalanceAmount);
                var byStatus = invoices.GroupBy(i => i.Status.ToString())
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Sum(x => x.BalanceAmount), $"{g.Count()} invoices", "Status", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.OutstandingDues, "Outstanding Fee Dues Report", "Unpaid and overdue student invoice balances",
                    filterSummary, now, invoices.Count,
                    [
                        new("Total Receivable", $"${totalBal:N2}", $"{invoices.Count} open invoices", totalBal > 0 ? "warning" : "success"),
                        new("Overdue Invoices", invoices.Count(i => i.Status == InvoiceStatus.Overdue).ToString(), "Past due date", "danger"),
                        new("Partially Paid", invoices.Count(i => i.Status == InvoiceStatus.PartiallyPaid).ToString(), "Installment balances", "info")
                    ],
                    byStatus, byStatus,
                    ["Invoice #", "Student", "Due Date", "Grand Total", "Collected", "Balance", "Status"],
                    invoices.OrderByDescending(i => i.BalanceAmount).Take(200).Select(i => (IReadOnlyList<string>)[
                        i.InvoiceNumber, students.GetValueOrDefault(i.StudentId, "Student"), i.DueDate.ToString("yyyy-MM-dd"),
                        $"{i.CurrencyCode} {i.GrandTotal:N2}", $"{i.CurrencyCode} {i.NetCollectedAmount:N2}", $"{i.CurrencyCode} {i.BalanceAmount:N2}", i.Status.ToString()
                    ]).ToList());
            }

            case ReportCategory.FacultyWorkload:
            {
                var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToListAsync(cancellationToken);
                var allocs = await dbContext.FacultySubjectAllocations.AsNoTracking().Where(a => a.TenantId == tenantId).ToListAsync(cancellationToken);
                var hoursByFaculty = allocs.GroupBy(a => a.FacultyMemberId).ToDictionary(g => g.Key, g => g.Sum(x => x.WeeklyHours));

                var series = faculty.Select((f, i) =>
                {
                    var hrs = hoursByFaculty.GetValueOrDefault(f.Id, 0m);
                    return new ReportChartPointDto($"{f.FirstName} {f.LastName}", hrs, f.Designation.ToString(), "Status", f.Status.ToString(), ChartPalette[i % ChartPalette.Length]);
                }).Take(10).ToList();

                var totalHrs = allocs.Sum(a => a.WeeklyHours);
                return new ReportDataResultDto(
                    ReportCategory.FacultyWorkload, "Faculty Teaching Workload Report", "Subject weekly hours and roster distribution",
                    filterSummary, now, faculty.Count,
                    [
                        new("Faculty Count", faculty.Count.ToString(), "Active & onboarding", "info"),
                        new("Allocated Weekly Hours", totalHrs.ToString("0.#"), $"{allocs.Count} subject assignments", "success"),
                        new("Avg Hours / Faculty", faculty.Count > 0 ? (totalHrs / faculty.Count).ToString("0.0") : "0", "Weekly load", "neutral")
                    ],
                    series, series,
                    ["Employee Code", "Faculty Name", "Designation", "Status", "Weekly Hours"],
                    faculty.Take(200).Select(f => (IReadOnlyList<string>)[
                        f.EmployeeCode, $"{f.FirstName} {f.LastName}", f.Designation.ToString(), f.Status.ToString(), hoursByFaculty.GetValueOrDefault(f.Id, 0m).ToString("0.#")
                    ]).ToList());
            }

            case ReportCategory.LibraryUsage:
            {
                var issues = await dbContext.LibraryBookIssues.AsNoTracking().Where(i => i.TenantId == tenantId).ToListAsync(cancellationToken);
                var books = await dbContext.LibraryBooks.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Title, cancellationToken);
                var penalties = issues.Sum(i => i.PenaltyAmount);
                var byStatus = issues.GroupBy(i => i.Status.ToString())
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()} issues", "Status", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.LibraryUsage, "Library Circulation & Fines Report", "Book issues, active loans, returns & penalties",
                    filterSummary, now, issues.Count,
                    [
                        new("Total Circulations", issues.Count.ToString(), $"{books.Count} catalog titles", "info"),
                        new("Currently Issued", issues.Count(i => i.Status == BookCirculationStatus.Issued).ToString(), "Checked out", "warning"),
                        new("Late Penalties", $"${penalties:N2}", "Assessed fines", "neutral")
                    ],
                    byStatus, byStatus,
                    ["Issue #", "Book Title", "Issued Date", "Due Date", "Penalty", "Status"],
                    issues.OrderByDescending(i => i.IssuedDate).Take(200).Select(i => (IReadOnlyList<string>)[
                        i.IssueNumber, books.GetValueOrDefault(i.LibraryBookId, "Book"), i.IssuedDate.ToString("yyyy-MM-dd"),
                        i.DueDate.ToString("yyyy-MM-dd"), $"${i.PenaltyAmount:N2}", i.Status.ToString()
                    ]).ToList());
            }

            case ReportCategory.HostelOccupancy:
            {
                var beds = await dbContext.HostelBeds.AsNoTracking().Where(b => b.TenantId == tenantId).ToListAsync(cancellationToken);
                var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
                var occupied = beds.Count(b => b.Status == HostelBedStatus.Occupied);
                var rate = beds.Count > 0 ? Math.Round((decimal)occupied / beds.Count * 100m, 1) : 0m;
                var byBldg = beds.GroupBy(b => buildings.GetValueOrDefault(b.HostelBuildingId, "Block"))
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(x => x.Status == HostelBedStatus.Occupied), $"of {g.Count()} beds", "Building", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.HostelOccupancy, "Hostel Bed & Occupancy Report", "Building capacity, occupied beds & availability",
                    filterSummary, now, beds.Count,
                    [
                        new("Occupancy Rate", $"{rate}%", $"{occupied} / {beds.Count} beds", "info"),
                        new("Occupied Beds", occupied.ToString(), "Assigned residents", "success"),
                        new("Available Beds", beds.Count(b => b.Status == HostelBedStatus.Available).ToString(), "Ready for allocation", "neutral")
                    ],
                    byBldg, byBldg,
                    ["Bed Code", "Building", "Status"],
                    beds.Take(200).Select(b => (IReadOnlyList<string>)[b.BedCode, buildings.GetValueOrDefault(b.HostelBuildingId, "Block"), b.Status.ToString()]).ToList());
            }

            case ReportCategory.TransportUtilization:
            {
                var passes = await dbContext.TransportStudentAssignments.AsNoTracking().Where(p => p.TenantId == tenantId).ToListAsync(cancellationToken);
                var routes = await dbContext.TransportRoutes.AsNoTracking().Where(r => r.TenantId == tenantId).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
                var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).ToListAsync(cancellationToken);
                var byRoute = passes.GroupBy(p => routes.GetValueOrDefault(p.TransportRouteId, "Route"))
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"{g.Count()} passes", "Route", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.TransportUtilization, "Transport Fleet & Route Utilization Report", "Active student passes across routes and fleet capacity",
                    filterSummary, now, passes.Count,
                    [
                        new("Active Transport Passes", passes.Count(p => p.Status == TransportAssignmentStatus.Active).ToString(), $"{passes.Count} total", "info"),
                        new("Fleet Capacity", vehicles.Sum(v => v.SeatingCapacity).ToString(), $"{vehicles.Count} vehicles", "success"),
                        new("Monthly Fee Volume", $"${passes.Sum(p => p.MonthlyFeeAmount):N2}", "Recurring billing", "neutral")
                    ],
                    byRoute, byRoute,
                    ["Pass #", "Route", "Start Date", "Monthly Fee", "Status"],
                    passes.Take(200).Select(p => (IReadOnlyList<string>)[
                        p.PassNumber, routes.GetValueOrDefault(p.TransportRouteId, "Route"), p.StartDate.ToString("yyyy-MM-dd"),
                        $"${p.MonthlyFeeAmount:N2}", p.Status.ToString()
                    ]).ToList());
            }

            case ReportCategory.PlacementStatistics:
            {
                var offers = await dbContext.PlacementOfferLetters.AsNoTracking().Where(o => o.TenantId == tenantId).ToListAsync(cancellationToken);
                var companies = await dbContext.PlacementCompanies.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
                var avgCtc = offers.Count > 0 ? Math.Round(offers.Average(o => o.AnnualPackageCtc), 2) : 0m;
                var byCompany = offers.GroupBy(o => companies.GetValueOrDefault(o.CompanyId, "Company"))
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"Avg ${Math.Round(g.Average(x => x.AnnualPackageCtc), 0):N0}", "Company", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.PlacementStatistics, "Placement Offers & CTC Analytics Report", "Recruiter offers, acceptance rate & package benchmarks",
                    filterSummary, now, offers.Count,
                    [
                        new("Total Offers Issued", offers.Count.ToString(), $"{companies.Count} employers", "info"),
                        new("Accepted Offers", offers.Count(o => o.Status == OfferLetterStatus.Accepted).ToString(), "Confirmed hires", "success"),
                        new("Average CTC", $"${avgCtc:N2}", "Annual package", "neutral")
                    ],
                    byCompany, byCompany,
                    ["Offer #", "Company", "Role", "Annual CTC", "Status"],
                    offers.OrderByDescending(o => o.AnnualPackageCtc).Take(200).Select(o => (IReadOnlyList<string>)[
                        o.OfferNumber, companies.GetValueOrDefault(o.CompanyId, "Employer"), o.JobTitle,
                        $"{o.CurrencyCode} {o.AnnualPackageCtc:N2}", o.Status.ToString()
                    ]).ToList());
            }

            default: // ReportCategory.SubscriptionAnalytics
            {
                var subs = await dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
                    .Where(s => !s.IsDeleted && s.TenantId == tenantId)
                    .ToListAsync(cancellationToken);
                var plans = await dbContext.SubscriptionPlans.IgnoreQueryFilters().AsNoTracking()
                    .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

                var mrr = subs.Sum(s => s.BillingCycle == BillingCycle.Annual ? Math.Round(s.UnitPriceSnapshot / 12m, 2) : s.UnitPriceSnapshot);
                var studentCount = await dbContext.Students.AsNoTracking().CountAsync(s => s.TenantId == tenantId, cancellationToken);
                var byStatus = subs.GroupBy(s => s.Status.ToString())
                    .Select((g, i) => new ReportChartPointDto(g.Key, g.Count(), $"${g.Sum(x => x.UnitPriceSnapshot):N2}", "Status", g.Key, ChartPalette[i % ChartPalette.Length])).ToList();

                return new ReportDataResultDto(
                    ReportCategory.SubscriptionAnalytics, "SaaS Subscription & Quota Analytics", "Plan lifecycle, billing commitments & student seat utilization",
                    filterSummary, now, subs.Count,
                    [
                        new("Normalized MRR", $"${mrr:N2}", "Monthly equivalent", "info"),
                        new("Active Subscriptions", subs.Count(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial).ToString(), "Tenant entitlement", "success"),
                        new("Current Student Seats", studentCount.ToString(), "Tenant usage", "neutral")
                    ],
                    byStatus, byStatus,
                    ["Plan", "Billing Cycle", "Unit Price", "Period End", "Status"],
                    subs.Select(s => (IReadOnlyList<string>)[
                        plans.GetValueOrDefault(s.SubscriptionPlanId, "Plan"), s.BillingCycle.ToString(),
                        $"{s.CurrencyCode} {s.UnitPriceSnapshot:N2}", s.CurrentPeriodEndUtc.ToString("yyyy-MM-dd"), s.Status.ToString()
                    ]).ToList());
            }
        }
    }

    private (string Persona, List<ReportCategory> Categories) ResolveRolePersonaAndCategories()
    {
        if (currentUserService.HasPermission(Permissions.Colleges.Read) ||
            currentUserService.HasPermission(Permissions.Reporting.Schedule))
        {
            return ("Executive / College Administrator", Enum.GetValues<ReportCategory>().ToList());
        }

        if (currentUserService.HasPermission(Permissions.Finance.Read) ||
            currentUserService.HasPermission(Permissions.Finance.Manage))
        {
            return ("Finance & Accounts", [
                ReportCategory.FeeCollection, ReportCategory.OutstandingDues,
                ReportCategory.Enrollment, ReportCategory.SubscriptionAnalytics
            ]);
        }

        if (currentUserService.HasPermission(Permissions.Placement.Read))
        {
            return ("Placement & Career Officer", [
                ReportCategory.PlacementStatistics, ReportCategory.AcademicPerformance, ReportCategory.Enrollment
            ]);
        }

        return ("Academic & Faculty", [
            ReportCategory.Attendance, ReportCategory.AcademicPerformance,
            ReportCategory.ExaminationResults, ReportCategory.FacultyWorkload, ReportCategory.LibraryUsage
        ]);
    }

    private Guid? ParseCurrentUserGuid() =>
        Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : null;

    private static ReportExecutionRecordDto MapExecutionDto(ReportExecutionRecord r) =>
        new(
            r.Id, r.ReportCode, r.Title, r.Category, r.Format, r.Status, r.IsBackgroundJob,
            r.ScheduledReportId, r.RowCount, r.FileName, r.ContentType, r.FileSizeBytes,
            r.RequestedByEmail, r.StartedAtUtc, r.CompletedAtUtc, r.ErrorMessage,
            r.DownloadCount, r.LastDownloadedAtUtc, r.LastDownloadedBy, r.CreatedAtUtc);

    private static ScheduledReportDto MapScheduleDto(ScheduledReportDefinition s) =>
        new(
            s.Id, s.Code, s.Name, s.Category, s.Format, s.Frequency, s.ScheduleLabel,
            s.RecipientsCsv, s.IsActive, s.NextRunAtUtc, s.LastRunAtUtc,
            s.LastExecutionRecordId, s.RunCount, s.CreatedByEmail);
}
