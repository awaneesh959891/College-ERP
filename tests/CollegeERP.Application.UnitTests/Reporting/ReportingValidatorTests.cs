using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Application.Reporting.Validators;
using CollegeERP.Domain.Reporting;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Reporting;

public sealed class ReportingValidatorTests
{
    [Fact]
    public void ReportingValidators_EnforceDateRangesAndScheduleFields()
    {
        var now = DateTimeOffset.UtcNow;

        var filterVal = new ReportFilterRequestValidator();
        filterVal.Validate(new ReportFilterRequest(
            null, ReportCategory.Admissions, now, now.AddDays(-1), null, null, null, null, null, null, null))
            .IsValid.ShouldBeFalse();
        filterVal.Validate(new ReportFilterRequest(
            null, ReportCategory.Admissions, now.AddDays(-7), now, null, null, "Enrolled", null, null, "Status", "Enrolled"))
            .IsValid.ShouldBeTrue();

        var runVal = new GenerateReportRunValidator();
        runVal.Validate(new GenerateReportRunRequest(
            null, "Admissions PDF", ReportCategory.Admissions, ReportExportFormat.Pdf, false,
            now, now.AddDays(-2), null, null, null, null, null)).IsValid.ShouldBeFalse();
        runVal.Validate(new GenerateReportRunRequest(
            null, "Admissions PDF", ReportCategory.Admissions, ReportExportFormat.Pdf, false,
            now.AddDays(-7), now, null, null, null, null, null)).IsValid.ShouldBeTrue();

        var schVal = new UpsertScheduledReportValidator();
        schVal.Validate(new UpsertScheduledReportRequest(
            null, "WEEKLY_DUES", "Weekly Dues", ReportCategory.OutstandingDues, ReportExportFormat.Pdf,
            ReportScheduleFrequency.Weekly, "Weekly", "", true, null, null, null, null, null))
            .IsValid.ShouldBeFalse();
        schVal.Validate(new UpsertScheduledReportRequest(
            null, "WEEKLY_DUES", "Weekly Dues", ReportCategory.OutstandingDues, ReportExportFormat.Pdf,
            ReportScheduleFrequency.Weekly, "Weekly", "finance@college.edu", true, null, null, null, null, null))
            .IsValid.ShouldBeTrue();
    }
}
