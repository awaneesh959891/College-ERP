using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Domain.Reporting;

namespace CollegeERP.Application.Reporting.Abstractions;

public interface IReportDocumentGenerator
{
    byte[] GeneratePdf(ReportDataResultDto data, string collegeName);
    byte[] GenerateExcel(ReportDataResultDto data, string collegeName);
    byte[] GenerateCsv(ReportDataResultDto data);
}

public interface IReportingService
{
    Task<RoleDashboardDto> GetRoleDashboardAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ReportDataResultDto> QueryReportAsync(ReportFilterRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReportExecutionRecordDto>> GetReportHistoryAsync(Guid? collegeId, ReportCategory? category, int take = 100, CancellationToken cancellationToken = default);
    Task<ReportExecutionRecordDto> CreateAndRunReportAsync(GenerateReportRunRequest request, CancellationToken cancellationToken = default);
    Task<ReportBinaryResultDto> DownloadReportAsync(Guid runId, Guid? collegeId, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReportDownloadLogDto>> GetDownloadLogsAsync(Guid? collegeId, Guid? runId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduledReportDto>> GetScheduledReportsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ScheduledReportDto> UpsertScheduledReportAsync(UpsertScheduledReportRequest request, CancellationToken cancellationToken = default);
    Task<ScheduledReportDto> ToggleScheduledReportAsync(Guid scheduleId, Guid? collegeId, bool isActive, CancellationToken cancellationToken = default);
    Task<ReportExecutionRecordDto> RunScheduledReportNowAsync(Guid scheduleId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ReportQueueProcessSummaryDto> ProcessPendingReportQueueAsync(Guid? collegeId, int batchSize = 50, CancellationToken cancellationToken = default);
}
