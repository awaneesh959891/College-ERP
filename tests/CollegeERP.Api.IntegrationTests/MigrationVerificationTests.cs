using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class MigrationVerificationTests
{
    [Fact]
    public void InitialIdentityAndTenancyMigrations_ShouldHaveNoPendingModelChanges_AndGenerateValidSqlScript()
    {
        var factory = new CollegeErpDbContextFactory();
        using var dbContext = factory.CreateDbContext([]);

        var migrations = dbContext.Database.GetMigrations().ToList();
        migrations.ShouldContain("20261217000000_InitialPlatformFoundation");
        migrations.ShouldContain("20261217120000_AddIdentityAndAccessManagement");
        migrations.ShouldContain("20261217140000_AddMultiCollegeSaasManagement");
        migrations.ShouldContain("20261217160000_AddCollegeAdministration");
        migrations.ShouldContain("20261217180000_AddAdmissionManagement");

        dbContext.Database.HasPendingModelChanges().ShouldBeFalse();

        var migrator = dbContext.Database.GetService<IMigrator>();
        var sqlScript = migrator.GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);

        sqlScript.ShouldContain("CREATE TABLE [platform].[AuditLogs]");
        sqlScript.ShouldContain("CREATE TABLE [platform].[OutboxMessages]");
        sqlScript.ShouldContain("CREATE TABLE [identity].[Users]");
        sqlScript.ShouldContain("CREATE TABLE [identity].[Roles]");
        sqlScript.ShouldContain("CREATE TABLE [identity].[Permissions]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[Colleges]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[Campuses]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[SubscriptionPlans]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[CollegeSubscriptions]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[CollegeFeatureOverrides]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[CollegeSettings]");
        sqlScript.ShouldContain("CREATE TABLE [tenancy].[TenantDataExportRequests]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Departments]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[AcademicPrograms]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Courses]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Branches]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Subjects]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Sections]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[AcademicYears]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Semesters]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Buildings]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Classrooms]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[Holidays]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[WorkingDayConfigs]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[AcademicCalendarEvents]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[CollegeNotices]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[DocumentTemplates]");
        sqlScript.ShouldContain("CREATE TABLE [admin].[ApprovalWorkflows]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionCycles]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionFormConfigs]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionQuotaRules]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionApplications]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionApplicationHistories]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionDocuments]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionPayments]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[EntranceExams]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[EntranceExamScores]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[CounselingSessions]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[CounselingAppointments]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[SeatAllocations]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[AdmissionOfferLetters]");
        sqlScript.ShouldContain("CREATE TABLE [admissions].[EnrolledStudentRecords]");
    }
}
