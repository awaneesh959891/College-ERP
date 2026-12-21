using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Reporting;

public sealed class ReportExecutionRecord : AuditableEntity<Guid>, ITenantEntity
{
    private ReportExecutionRecord() { }

    public Guid TenantId { get; private set; }
    public string ReportCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public ReportCategory Category { get; private set; }
    public ReportExportFormat Format { get; private set; }
    public ReportRunStatus Status { get; private set; } = ReportRunStatus.Queued;
    public bool IsBackgroundJob { get; private set; }
    public Guid? ScheduledReportId { get; private set; }
    public string FiltersJson { get; private set; } = "{}";
    public DateTimeOffset? FromDateUtc { get; private set; }
    public DateTimeOffset? ToDateUtc { get; private set; }
    public int RowCount { get; private set; }
    public string SummaryJson { get; private set; } = "{}";
    public string? StorageKey { get; private set; }
    public string? FileName { get; private set; }
    public string? ContentType { get; private set; }
    public long FileSizeBytes { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public string RequestedByEmail { get; private set; } = string.Empty;
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int DownloadCount { get; private set; }
    public DateTimeOffset? LastDownloadedAtUtc { get; private set; }
    public string? LastDownloadedBy { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ReportExecutionRecord Create(
        Guid tenantId,
        string reportCode,
        string title,
        ReportCategory category,
        ReportExportFormat format,
        bool isBackgroundJob,
        Guid? scheduledReportId,
        string filtersJson,
        DateTimeOffset? fromDateUtc,
        DateTimeOffset? toDateUtc,
        Guid requestedByUserId,
        string requestedByEmail) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ReportCode = reportCode.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Category = category,
        Format = format,
        Status = ReportRunStatus.Queued,
        IsBackgroundJob = isBackgroundJob,
        ScheduledReportId = scheduledReportId,
        FiltersJson = string.IsNullOrWhiteSpace(filtersJson) ? "{}" : filtersJson,
        FromDateUtc = fromDateUtc,
        ToDateUtc = toDateUtc,
        RequestedByUserId = requestedByUserId,
        RequestedByEmail = requestedByEmail.Trim()
    };

    public void MarkProcessing(DateTimeOffset now)
    {
        Status = ReportRunStatus.Processing;
        StartedAtUtc ??= now;
    }

    public void MarkCompleted(
        int rowCount,
        string summaryJson,
        string storageKey,
        string fileName,
        string contentType,
        long fileSizeBytes,
        DateTimeOffset now)
    {
        Status = ReportRunStatus.Completed;
        RowCount = Math.Max(0, rowCount);
        SummaryJson = string.IsNullOrWhiteSpace(summaryJson) ? "{}" : summaryJson;
        StorageKey = storageKey.Trim();
        FileName = fileName.Trim();
        ContentType = contentType.Trim();
        FileSizeBytes = Math.Max(0, fileSizeBytes);
        StartedAtUtc ??= now;
        CompletedAtUtc = now;
        ErrorMessage = null;
    }

    public void MarkFailed(string errorMessage, DateTimeOffset now)
    {
        Status = ReportRunStatus.Failed;
        ErrorMessage = errorMessage.Length > 1500 ? errorMessage[..1500] : errorMessage;
        StartedAtUtc ??= now;
        CompletedAtUtc = now;
    }

    public void RecordDownload(string actorEmail, DateTimeOffset now)
    {
        DownloadCount++;
        LastDownloadedAtUtc = now;
        LastDownloadedBy = actorEmail.Trim();
    }
}

public sealed class ReportDownloadLog : Entity<Guid>, ITenantEntity
{
    private ReportDownloadLog() { }

    public Guid TenantId { get; private set; }
    public Guid ReportExecutionRecordId { get; private set; }
    public string ReportCode { get; private set; } = string.Empty;
    public ReportCategory Category { get; private set; }
    public ReportExportFormat Format { get; private set; }
    public Guid DownloadedByUserId { get; private set; }
    public string DownloadedByEmail { get; private set; } = string.Empty;
    public DateTimeOffset DownloadedAtUtc { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ReportDownloadLog Create(
        Guid tenantId,
        Guid reportExecutionRecordId,
        string reportCode,
        ReportCategory category,
        ReportExportFormat format,
        Guid downloadedByUserId,
        string downloadedByEmail,
        DateTimeOffset downloadedAtUtc,
        string? ipAddress,
        string? userAgent) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ReportExecutionRecordId = reportExecutionRecordId,
        ReportCode = reportCode.Trim().ToUpperInvariant(),
        Category = category,
        Format = format,
        DownloadedByUserId = downloadedByUserId,
        DownloadedByEmail = downloadedByEmail.Trim(),
        DownloadedAtUtc = downloadedAtUtc,
        IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim(),
        UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent[..Math.Min(userAgent.Length, 300)]
    };
}

public sealed class ScheduledReportDefinition : AuditableEntity<Guid>, ITenantEntity
{
    private ScheduledReportDefinition() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ReportCategory Category { get; private set; }
    public ReportExportFormat Format { get; private set; }
    public ReportScheduleFrequency Frequency { get; private set; } = ReportScheduleFrequency.Weekly;
    public string ScheduleLabel { get; private set; } = string.Empty;
    public string FiltersJson { get; private set; } = "{}";
    public string RecipientsCsv { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset NextRunAtUtc { get; private set; }
    public DateTimeOffset? LastRunAtUtc { get; private set; }
    public Guid? LastExecutionRecordId { get; private set; }
    public int RunCount { get; private set; }
    public string CreatedByEmail { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ScheduledReportDefinition Create(
        Guid tenantId,
        string code,
        string name,
        ReportCategory category,
        ReportExportFormat format,
        ReportScheduleFrequency frequency,
        string scheduleLabel,
        string filtersJson,
        string recipientsCsv,
        DateTimeOffset nextRunAtUtc,
        string createdByEmail) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Category = category,
        Format = format,
        Frequency = frequency,
        ScheduleLabel = string.IsNullOrWhiteSpace(scheduleLabel) ? frequency.ToString() : scheduleLabel.Trim(),
        FiltersJson = string.IsNullOrWhiteSpace(filtersJson) ? "{}" : filtersJson,
        RecipientsCsv = recipientsCsv.Trim(),
        IsActive = true,
        NextRunAtUtc = nextRunAtUtc,
        CreatedByEmail = createdByEmail.Trim()
    };

    public void Update(
        string name,
        ReportCategory category,
        ReportExportFormat format,
        ReportScheduleFrequency frequency,
        string scheduleLabel,
        string filtersJson,
        string recipientsCsv,
        bool isActive)
    {
        Name = name.Trim();
        Category = category;
        Format = format;
        Frequency = frequency;
        ScheduleLabel = string.IsNullOrWhiteSpace(scheduleLabel) ? frequency.ToString() : scheduleLabel.Trim();
        FiltersJson = string.IsNullOrWhiteSpace(filtersJson) ? "{}" : filtersJson;
        RecipientsCsv = recipientsCsv.Trim();
        IsActive = isActive;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void MarkExecuted(Guid executionRecordId, DateTimeOffset now)
    {
        LastRunAtUtc = now;
        LastExecutionRecordId = executionRecordId;
        RunCount++;
        NextRunAtUtc = Frequency switch
        {
            ReportScheduleFrequency.Daily => now.AddDays(1),
            ReportScheduleFrequency.Weekly => now.AddDays(7),
            ReportScheduleFrequency.Monthly => now.AddMonths(1),
            _ => now.AddDays(7)
        };
    }
}
