using CollegeERP.Domain.Reporting;

namespace CollegeERP.Application.Reporting.Dtos;

public sealed record ReportFilterRequest(
    Guid? CollegeId,
    ReportCategory Category,
    DateTimeOffset? FromDateUtc,
    DateTimeOffset? ToDateUtc,
    Guid? DepartmentId,
    Guid? CourseId,
    string? StatusFilter,
    string? SearchText,
    string? GroupBy,
    string? DrillDownDimension,
    string? DrillDownValue);

public sealed record ReportKpiDto(
    string Label,
    string Value,
    string? Hint,
    string Tone);

public sealed record ReportChartPointDto(
    string Label,
    decimal Value,
    string? SubLabel,
    string? DrillDownDimension,
    string? DrillDownValue,
    string? ColorHex);

public sealed record ReportDataResultDto(
    ReportCategory Category,
    string Title,
    string Subtitle,
    string AppliedFiltersSummary,
    DateTimeOffset GeneratedAtUtc,
    int TotalRows,
    IReadOnlyList<ReportKpiDto> Kpis,
    IReadOnlyList<ReportChartPointDto> PrimarySeries,
    IReadOnlyList<ReportChartPointDto> DistributionSlices,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public sealed record RoleCategoryHighlightDto(
    ReportCategory Category,
    string Title,
    string PrimaryMetricLabel,
    string PrimaryMetricValue,
    string SecondaryDetail);

public sealed record RoleDashboardDto(
    string Persona,
    string CollegeName,
    IReadOnlyList<ReportCategory> AllowedCategories,
    IReadOnlyList<ReportKpiDto> HeadlineKpis,
    IReadOnlyList<RoleCategoryHighlightDto> CategoryHighlights,
    IReadOnlyList<ReportExecutionRecordDto> RecentRuns);

public sealed record GenerateReportRunRequest(
    Guid? CollegeId,
    string? Title,
    ReportCategory Category,
    ReportExportFormat Format,
    bool RunInBackground,
    DateTimeOffset? FromDateUtc,
    DateTimeOffset? ToDateUtc,
    string? StatusFilter,
    string? SearchText,
    string? GroupBy,
    string? DrillDownDimension,
    string? DrillDownValue);

public sealed record ReportExecutionRecordDto(
    Guid Id,
    string ReportCode,
    string Title,
    ReportCategory Category,
    ReportExportFormat Format,
    ReportRunStatus Status,
    bool IsBackgroundJob,
    Guid? ScheduledReportId,
    int RowCount,
    string? FileName,
    string? ContentType,
    long FileSizeBytes,
    string RequestedByEmail,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? ErrorMessage,
    int DownloadCount,
    DateTimeOffset? LastDownloadedAtUtc,
    string? LastDownloadedBy,
    DateTimeOffset CreatedAtUtc);

public sealed record ReportDownloadLogDto(
    Guid Id,
    Guid ReportExecutionRecordId,
    string ReportCode,
    ReportCategory Category,
    ReportExportFormat Format,
    string DownloadedByEmail,
    DateTimeOffset DownloadedAtUtc,
    string? IpAddress);

public sealed record ReportBinaryResultDto(
    string FileName,
    string ContentType,
    byte[] ContentBytes);

public sealed record ScheduledReportDto(
    Guid Id,
    string Code,
    string Name,
    ReportCategory Category,
    ReportExportFormat Format,
    ReportScheduleFrequency Frequency,
    string ScheduleLabel,
    string RecipientsCsv,
    bool IsActive,
    DateTimeOffset NextRunAtUtc,
    DateTimeOffset? LastRunAtUtc,
    Guid? LastExecutionRecordId,
    int RunCount,
    string CreatedByEmail);

public sealed record UpsertScheduledReportRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    ReportCategory Category,
    ReportExportFormat Format,
    ReportScheduleFrequency Frequency,
    string? ScheduleLabel,
    string RecipientsCsv,
    bool IsActive,
    DateTimeOffset? NextRunAtUtc,
    DateTimeOffset? FromDateUtc,
    DateTimeOffset? ToDateUtc,
    string? StatusFilter,
    string? SearchText);

public sealed record ReportQueueProcessSummaryDto(
    int QueuedRunsProcessed,
    int DueSchedulesExecuted,
    int FailedCount);
