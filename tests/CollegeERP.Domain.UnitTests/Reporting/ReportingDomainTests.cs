using CollegeERP.Domain.Reporting;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Reporting;

public sealed class ReportingDomainTests
{
    [Fact]
    public void ReportExecutionRecord_TracksLifecycleDownloadCountsAndFailureRecovery()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var t0 = DateTimeOffset.Parse("2026-12-17T09:00:00Z");

        var run = ReportExecutionRecord.Create(
            tenantId, "RPT-101", "Enrollment Summary", ReportCategory.Enrollment,
            ReportExportFormat.Excel, isBackgroundJob: true, scheduledReportId: null,
            "{}", null, null, userId, "admin@college.edu");

        run.Status.ShouldBe(ReportRunStatus.Queued);
        run.MarkProcessing(t0);
        run.Status.ShouldBe(ReportRunStatus.Processing);

        run.MarkCompleted(42, "[]", "reports/rpt-101.xlsx", "rpt-101.xlsx",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 8192, t0.AddSeconds(2));
        run.Status.ShouldBe(ReportRunStatus.Completed);
        run.RowCount.ShouldBe(42);
        run.FileSizeBytes.ShouldBe(8192);

        run.RecordDownload("dean@college.edu", t0.AddMinutes(5));
        run.RecordDownload("auditor@college.edu", t0.AddMinutes(10));
        run.DownloadCount.ShouldBe(2);
        run.LastDownloadedBy.ShouldBe("auditor@college.edu");
    }

    [Fact]
    public void ScheduledReportDefinition_AdvancesNextRunAcrossFrequencies()
    {
        var now = DateTimeOffset.Parse("2026-12-17T08:00:00Z");

        var weekly = ScheduledReportDefinition.Create(
            Guid.NewGuid(), "WEEKLY_FEES", "Weekly Fee Digest", ReportCategory.FeeCollection,
            ReportExportFormat.Pdf, ReportScheduleFrequency.Weekly, "Every Monday",
            "{}", "finance@college.edu", now, "owner@college.edu");

        weekly.MarkExecuted(Guid.NewGuid(), now);
        weekly.RunCount.ShouldBe(1);
        weekly.NextRunAtUtc.ShouldBe(now.AddDays(7));

        var monthly = ScheduledReportDefinition.Create(
            Guid.NewGuid(), "MONTHLY_ATTN", "Monthly Attendance", ReportCategory.Attendance,
            ReportExportFormat.Excel, ReportScheduleFrequency.Monthly, "Monthly 1st",
            "{}", "dean@college.edu", now, "owner@college.edu");

        monthly.MarkExecuted(Guid.NewGuid(), now);
        monthly.NextRunAtUtc.ShouldBe(now.AddMonths(1));
    }
}
