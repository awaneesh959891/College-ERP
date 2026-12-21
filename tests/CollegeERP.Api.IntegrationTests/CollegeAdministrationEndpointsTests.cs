using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class CollegeAdministrationEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public CollegeAdministrationEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndAdministrationCrudImportExportFilteringAndTenantIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("admin.phase4@collegeerp.edu", "PhaseFour", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        plans.ShouldNotBeNull();
        var growthPlan = plans.First(p => p.Code == "GROWTH");

        // Provision College A and College B
        var createARes = await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "ADMA",
                "admin-college-a",
                "Admin College Alpha",
                "ACA",
                "Alpha Owner",
                "alpha.owner@adma.edu",
                null,
                "Boston",
                "MA",
                "USA",
                growthPlan.Id,
                BillingCycle.Annual,
                StartTrial: true,
                ActivateImmediately: true,
                AssignOwnerFirstName: "Alpha",
                AssignOwnerLastName: "Owner",
                AssignOwnerEmail: "alpha.owner@adma.edu"),
            JsonOptions);
        createARes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var collegeA = (await createARes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var createBRes = await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "ADMB",
                "admin-college-b",
                "Admin College Beta",
                "ACB",
                "Beta Owner",
                "beta.owner@admb.edu",
                null,
                "Austin",
                "TX",
                "USA",
                growthPlan.Id,
                BillingCycle.Annual,
                StartTrial: true,
                ActivateImmediately: true,
                AssignOwnerFirstName: "Beta",
                AssignOwnerLastName: "Owner",
                AssignOwnerEmail: "beta.owner@admb.edu"),
            JsonOptions);
        createBRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var collegeB = (await createBRes.Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var clientA = await ActivateAndLoginTenantUserAsync("alpha.owner@adma.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("beta.owner@admb.edu", "BetaStrong!2026");

        // 1. Academic Structure CRUD chain on College A
        var campusA = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/colleges/{collegeA.Id}/campuses",
            new CreateCampusRequest("NORTH", "North Science Campus", "100 Campus Rd", "Boston", "MA", "USA", "02115", null, null, 2000, false),
            JsonOptions)).Content.ReadFromJsonAsync<CampusDto>(JsonOptions))!;

        var deptRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "cse", "Computer Science & Engineering", "CS", "Dr. Hopper", "cse@adma.edu", null, "Flagship CS dept"),
            JsonOptions);
        deptRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var dept = (await deptRes.Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;
        dept.Code.ShouldBe("CSE");
        dept.CampusId.ShouldBe(campusA.Id);

        var prog = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "btech", "Bachelor of Technology", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "btech-cs", "B.Tech Computer Science", null, CourseDeliveryMode.FullTime, 180),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "cs-ai", "Artificial Intelligence", "ML & Systems", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var year = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "Academic Year 2026-2027", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var semester = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, year.Id, "FALL26", "Fall Semester 2026", 1, new DateOnly(2026, 8, 3), new DateOnly(2026, 12, 18), new DateOnly(2026, 8, 20), new DateOnly(2026, 12, 1), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var building = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "blka", "Turing Block", 5, BuildingBlockType.Academic, "East wing"),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var classroom = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "101", "Smart Lecture Hall 101", 1, ClassroomType.SmartClass, 75, true, true, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var subject = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 3, "cs301", "Algorithms & Data Structures", SubjectType.Theory, 4m, 100, 40, 4, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;
        subject.Credits.ShouldBe(4m);

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, year.Id, semester.Id, "csai-a", "Section A", 60, "Prof. Dijkstra", classroom.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;
        section.DefaultClassroomId.ShouldBe(classroom.Id);

        // 2. Working days, Holiday, Calendar Event, Notice, Template (with v2 bump), Approval Workflow
        var wdRes = await clientA.PutAsJsonAsync(
            "/api/v1/admin/working-days",
            new BulkUpsertWorkingDaysRequest(
                null,
                null,
                [
                    new WorkingDayItemRequest(1, true, false, "09:00", "17:00", null),
                    new WorkingDayItemRequest(2, true, false, "09:00", "17:00", null),
                    new WorkingDayItemRequest(3, true, false, "09:00", "17:00", null),
                    new WorkingDayItemRequest(4, true, false, "09:00", "17:00", null),
                    new WorkingDayItemRequest(5, true, false, "09:00", "16:30", null),
                    new WorkingDayItemRequest(6, true, true, "09:00", "13:00", "Half day"),
                    new WorkingDayItemRequest(0, false, false, "09:00", "17:00", "Sunday off")
                ]),
            JsonOptions);
        wdRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var wdList = (await wdRes.Content.ReadFromJsonAsync<List<WorkingDayDto>>(JsonOptions))!;
        wdList.Count.ShouldBe(7);

        var holidayRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/holidays",
            new UpsertHolidayRequest(null, year.Id, null, "Foundation Day", new DateOnly(2026, 9, 15), null, HolidayType.Institutional, true, "Annual celebration"),
            JsonOptions);
        holidayRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var evtRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/calendar-events",
            new UpsertAcademicCalendarEventRequest(null, year.Id, semester.Id, "Freshers Orientation", CalendarEventType.Orientation, new DateOnly(2026, 8, 3), new DateOnly(2026, 8, 5), null, true),
            JsonOptions);
        evtRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var noticeRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/notices",
            new UpsertCollegeNoticeRequest(null, campusA.Id, dept.Id, "Fall Timetable Published", "Classes commence Monday 9 AM.", NoticeCategory.Academic, NoticePriority.High, NoticeAudience.Students, null, true, true),
            JsonOptions);
        noticeRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var tplCreate = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/document-templates",
            new UpsertDocumentTemplateRequest(null, "bonafide", "Bonafide Certificate", DocumentTemplateCategory.Certificate, "Bonafide for {{StudentName}}", "This certifies {{StudentName}}.", "StudentName"),
            JsonOptions)).Content.ReadFromJsonAsync<DocumentTemplateDto>(JsonOptions))!;
        tplCreate.Version.ShouldBe(1);

        var tplUpdate = (await (await clientA.PutAsJsonAsync(
            $"/api/v1/admin/document-templates/{tplCreate.Id}",
            new UpsertDocumentTemplateRequest(null, "bonafide", "Bonafide Certificate", DocumentTemplateCategory.Certificate, "Bonafide for {{StudentName}}", "Updated body for {{StudentName}}.", "StudentName,RollNumber"),
            JsonOptions)).Content.ReadFromJsonAsync<DocumentTemplateDto>(JsonOptions))!;
        tplUpdate.Version.ShouldBe(2);

        var wfRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/approval-workflows",
            new UpsertApprovalWorkflowRequest(
                null,
                "wf-leave",
                "Student Leave Approval",
                WorkflowModule.Leave,
                "Two-stage leave approval",
                [
                    new ApprovalWorkflowStepDto(1, "Advisor Check", "Faculty", 24, true),
                    new ApprovalWorkflowStepDto(2, "HOD Approval", "HOD", 48, true)
                ]),
            JsonOptions);
        wfRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // 3. CSV Bulk Import (1 valid row + 1 invalid row reported)
        using var csvForm = new MultipartFormDataContent();
        var csvBytes = Encoding.UTF8.GetBytes("Code,Name,ShortName,HeadOfDepartment,Email,PhoneNumber,CampusCode,IsActive\nECE,Electronics Engineering,EC,Dr. Bell,ece@adma.edu,,NORTH,true\n,Missing Code,,,,,,,\n");
        var csvFileContent = new ByteArrayContent(csvBytes);
        csvFileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/csv");
        csvForm.Add(csvFileContent, "file", "departments.csv");

        var importRes = await clientA.PostAsync("/api/v1/admin/structure/departments/import", csvForm);
        importRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var importSummary = (await importRes.Content.ReadFromJsonAsync<BulkImportResultDto>(JsonOptions))!;
        importSummary.TotalRows.ShouldBe(2);
        importSummary.ImportedCount.ShouldBe(1);
        importSummary.SkippedCount.ShouldBe(1);
        importSummary.Errors.Count.ShouldBe(1);

        // 4. Search, filter, sort, pagination check
        var pagedDepts = await clientA.GetFromJsonAsync<PagedResponse<DepartmentDto>>(
            "/api/v1/admin/structure/departments?searchTerm=Electronics&pageNumber=1&pageSize=10&sortBy=code&sortDirection=asc",
            JsonOptions);
        pagedDepts.ShouldNotBeNull();
        pagedDepts.TotalCount.ShouldBe(1);
        pagedDepts.Items.First().Code.ShouldBe("ECE");

        // 5. Real OpenXML .xlsx Export verification
        var exportResp = await clientA.GetAsync("/api/v1/admin/structure/departments/export?pageNumber=1&pageSize=20");
        exportResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        exportResp.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        await using var xlsxStream = await exportResp.Content.ReadAsStreamAsync();
        using var zip = new ZipArchive(xlsxStream, ZipArchiveMode.Read);
        var sheetEntry = zip.GetEntry("xl/worksheets/sheet1.xml");
        sheetEntry.ShouldNotBeNull();
        using var reader = new StreamReader(sheetEntry.Open());
        var sheetXml = await reader.ReadToEndAsync();
        sheetXml.ShouldContain("CSE");
        sheetXml.ShouldContain("Computer Science");
        sheetXml.ShouldContain("ECE");

        // 6. Overview KPI check
        var overviewA = await clientA.GetFromJsonAsync<AdminOverviewDto>("/api/v1/admin/overview", JsonOptions);
        overviewA.ShouldNotBeNull();
        overviewA.DepartmentCount.ShouldBe(2);
        overviewA.ProgramCount.ShouldBe(1);
        overviewA.CourseCount.ShouldBe(1);
        overviewA.BranchCount.ShouldBe(1);
        overviewA.SubjectCount.ShouldBe(1);
        overviewA.SectionCount.ShouldBe(1);
        overviewA.BuildingCount.ShouldBe(1);
        overviewA.ClassroomCount.ShouldBe(1);
        overviewA.HolidayCount.ShouldBe(1);
        overviewA.CalendarEventCount.ShouldBe(1);
        overviewA.PublishedNoticeCount.ShouldBe(1);
        overviewA.DocumentTemplateCount.ShouldBe(1);
        overviewA.ActiveWorkflowCount.ShouldBe(1);
        overviewA.ConfiguredWorkingDaysCount.ShouldBe(6);
        overviewA.CurrentAcademicYearName.ShouldBe("Academic Year 2026-2027");
        overviewA.CurrentSemesterName.ShouldBe("Fall Semester 2026");

        // 7. Strict Tenant Isolation: Client B cannot read Client A data, cannot spoof CollegeId A, cannot mutate A's records
        var deptsForB = await clientB.GetFromJsonAsync<PagedResponse<DepartmentDto>>(
            "/api/v1/admin/structure/departments?pageNumber=1&pageSize=20",
            JsonOptions);
        deptsForB.ShouldNotBeNull();
        deptsForB.TotalCount.ShouldBe(0);

        var spoofedGet = await clientB.GetAsync($"/api/v1/admin/structure/departments?collegeId={collegeA.Id}");
        spoofedGet.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var spoofedDelete = await clientB.DeleteAsync($"/api/v1/admin/structure/departments/{dept.Id}");
        spoofedDelete.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var spoofedExport = await clientB.GetAsync($"/api/v1/admin/structure/departments/export?collegeId={collegeA.Id}");
        spoofedExport.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 8. Verify Security Audit Trail recorded College A Administration actions
        var auditLogs = await clientA.GetFromJsonAsync<PagedResponse<AuditLogDto>>(
            $"/api/v1/colleges/{collegeA.Id}/audit-logs?pageNumber=1&pageSize=50",
            JsonOptions);
        auditLogs.ShouldNotBeNull();
        auditLogs.Items.ShouldContain(a => a.Action == "DEPARTMENT_CREATED");
        auditLogs.Items.ShouldContain(a => a.Action == "DEPARTMENTS_BULK_IMPORTED");
        auditLogs.Items.ShouldContain(a => a.Action == "WORKING_DAYS_UPDATED");
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        string rawToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters().FirstAsync(i => i.Email == email);
            rawToken = $"invite-{email}";
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!
                .SetValue(inv, IdentityHelpers.HashToken(rawToken));
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawToken, "Tenant", "Owner", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password));
        loginRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await RefreshCsrfHeaderAsync(client);

        return client;
    }

    private static async Task RefreshCsrfHeaderAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf-token");
        resp.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        if (resp.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var cookie in setCookies)
            {
                if (cookie.StartsWith("XSRF-TOKEN=", StringComparison.OrdinalIgnoreCase))
                {
                    var raw = cookie.Split(';')[0]["XSRF-TOKEN=".Length..];
                    var token = Uri.UnescapeDataString(raw);
                    client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
                    client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
                    return;
                }
            }
        }
    }
}
