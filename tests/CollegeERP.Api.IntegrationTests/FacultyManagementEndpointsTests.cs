using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class FacultyManagementEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public FacultyManagementEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndFacultyLifecycle_PortalAttendanceMarksAndTenantIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("fac7.super@collegeerp.edu", "PhaseSeven", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        // Provision Tenant A & Tenant B
        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "FAC7A", "fac7-alpha", "Faculty Alpha University", "FAU",
                "Alpha Owner", "owner.fac7a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.fac7a@alpha.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "FAC7B", "fac7-beta", "Faculty Beta Institute", "FBI",
                "Beta Owner", "owner.fac7b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.fac7b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var clientA = await ActivateAndLoginTenantUserAsync("owner.fac7a@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.fac7b@beta.edu", "BetaStrong!2026");

        // 1. Setup Academic Structure in College A
        var ay1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay1.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, null, "CSE", "Computer Science", "CS", "Dr. Alan Turing", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "BTCS", "B.Tech CS", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSDS", "Data Science", "DS", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var subject = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS201", "Algorithms", SubjectType.Theory, 4m, 100, 40, 4, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay1.Id, sem1.Id, "SEC-A", "Section A", 60, "Dr. Alan Turing", null),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        // 2. Create Primary Faculty (Alan Turing) & Substitute Faculty (Grace Hopper)
        var createAlanRes = await clientA.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Alan", null, "Turing",
                "alan.turing@alpha.edu", "555-3001",
                new DateOnly(1982, 6, 23), "Male",
                "10 Computation Row", "Boston", "MA", "USA", "02115",
                null, dept.Id, FacultyDesignation.Professor, EmploymentType.FullTime,
                "Algorithms & Complexity", new DateOnly(2026, 7, 15), new DateOnly(2027, 1, 15),
                18m, "CS-401", null, false),
            JsonOptions);
        createAlanRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var alan = (await createAlanRes.Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;
        alan.Status.ShouldBe(FacultyStatus.Onboarding);

        var onboardRes = await clientA.PostAsync($"/api/v1/faculty/{alan.Id}/complete-onboarding", null);
        onboardRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await onboardRes.Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!.Status.ShouldBe(FacultyStatus.Active);

        var grace = (await (await clientA.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Grace", null, "Hopper",
                "grace.hopper@alpha.edu", "555-3002",
                new DateOnly(1980, 12, 9), "Female",
                "20 Compiler Lane", "Boston", "MA", "USA", "02115",
                null, dept.Id, FacultyDesignation.AssociateProfessor, EmploymentType.FullTime,
                "Compilers", new DateOnly(2026, 7, 15), null,
                18m, "CS-402", null, true),
            JsonOptions)).Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;

        // Tenant B isolation: Tenant B must NOT read Faculty from Tenant A
        (await clientB.GetAsync($"/api/v1/faculty/{alan.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // 3. Qualifications, Employment History, Department Assignment, Document Upload & Allocations
        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/qualifications",
            new UpsertFacultyQualificationRequest(null, null, "Ph.D.", "Computer Science", "Princeton University", "Princeton", 2012, "Distinction", true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/employment-history",
            new UpsertFacultyEmploymentHistoryRequest(null, null, "MIT CSAIL", "Research Scientist", "Theory Group", new DateOnly(2016, 1, 1), new DateOnly(2026, 6, 30), false, "Led complexity research"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/department-assignments",
            new CreateFacultyDepartmentAssignmentRequest(null, dept.Id, "Professor & Chair", true, new DateOnly(2026, 7, 15), null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using (var docContent = new MultipartFormDataContent())
        {
            docContent.Add(new StringContent("Credential"), "documentCategory");
            docContent.Add(new StringContent("PhD Degree Certificate"), "documentName");
            docContent.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("FACULTY-PDF")), "file", "phd.pdf");
            (await clientA.PostAsync($"/api/v1/faculty/{alan.Id}/documents", docContent)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/subject-allocations",
            new CreateFacultySubjectAllocationRequest(null, ay1.Id, sem1.Id, course.Id, branch.Id, subject.Id, section.Id, 4m, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/class-allocations",
            new CreateFacultyClassAllocationRequest(null, ay1.Id, sem1.Id, section.Id, "Class Advisor", true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Timetable slot + overlap detection (409 Conflict)
        var monday = DayOfWeek.Monday;
        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/timetable",
            new CreateFacultyTimetableSlotRequest(null, course.Id, branch.Id, section.Id, sem1.Id, subject.Id, "Algorithms", "Room 301", monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "Lecture"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var conflictSlot = await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/timetable",
            new CreateFacultyTimetableSlotRequest(null, course.Id, branch.Id, section.Id, sem1.Id, subject.Id, "Algorithms Lab", "Room 302", monday, new TimeOnly(9, 30), new TimeOnly(10, 30), "Lab"),
            JsonOptions);
        conflictSlot.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // 4. Invite Faculty User (Alan) & Link Account
        Guid facultyRoleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var normFaculty = SystemRoles.Faculty.ToUpperInvariant();
            facultyRoleId = await db.Roles
                .Where(r => r.TenantId == null && r.NormalizedName == normFaculty)
                .Select(r => r.Id)
                .FirstAsync();
        }

        (await clientA.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest("alan.turing@alpha.edu", "Alan", "Turing", facultyRoleId),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var facultyClient = await ActivateAndLoginTenantUserAsync("alan.turing@alpha.edu", "AlanStrong!2026");

        Guid alanUserId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            alanUserId = await db.Users.IgnoreQueryFilters()
                .Where(u => u.Email == "alan.turing@alpha.edu")
                .Select(u => u.Id)
                .FirstAsync();
        }

        (await clientA.PutAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/link-user",
            new LinkFacultyUserRequest(null, alanUserId),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Role Isolation: Faculty user must be blocked (403) from administrative faculty directory endpoints
        (await facultyClient.GetAsync("/api/v1/faculty")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 5. Create Student & Course Registration in College A to verify Faculty -> SIS Integration
        var student = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-09", "Liam", null, "Nguyen",
                "liam.nguyen@alpha.edu", "555-8901",
                new DateOnly(2006, 5, 20), StudentGender.Male, "A+", "Domestic", "General",
                "44 Quad Ave", null, "Boston", "MA", "USA", "02115",
                null, dept.Id, prog.Id, course.Id, branch.Id, ay1.Id, sem1.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/semester-registrations",
            new CreateSemesterRegistrationRequest(null, ay1.Id, sem1.Id, section.Id, 1, "Term 1"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var crsReg = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/course-registrations",
            new CreateCourseRegistrationRequest(null, ay1.Id, sem1.Id, subject.Id, section.Id, false),
            JsonOptions)).Content.ReadFromJsonAsync<StudentCourseRegistrationDto>(JsonOptions))!;

        // 6. Leave Request (Faculty submits -> Admin approves) + Substitution + Exam + Performance
        var leaveRes = await facultyClient.PostAsJsonAsync(
            "/api/v1/faculty-portal/leaves",
            new CreateFacultyLeaveRequestCommand(null, FacultyLeaveType.Conference, new DateOnly(2026, 10, 5), new DateOnly(2026, 10, 6), "ACM Symposium"),
            JsonOptions);
        leaveRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var leave = (await leaveRes.Content.ReadFromJsonAsync<FacultyLeaveRequestDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/leaves/{leave.Id}/review",
            new ReviewFacultyLeaveRequestCommand(null, true, "Approved; cover arranged"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var subRes = await clientA.PostAsJsonAsync(
            "/api/v1/faculty/substitutions",
            new CreateFacultySubstitutionRequest(
                null, alan.Id, grace.Id, leave.Id, subject.Id, section.Id,
                "Algorithms", new DateOnly(2026, 10, 5), new TimeOnly(9, 0), new TimeOnly(10, 0),
                "Room 301", "Covering ACM Symposium leave"),
            JsonOptions);
        subRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var sub = (await subRes.Content.ReadFromJsonAsync<FacultySubstitutionDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/substitutions/{sub.Id}/respond",
            new RespondSubstitutionRequest(null, SubstitutionStatus.Accepted, "Confirmed"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/exam-responsibilities",
            new CreateFacultyExamResponsibilityRequest(
                null, course.Id, sem1.Id, subject.Id, "Algorithms Midterm", "Algorithms",
                ExamDutyRole.ChiefSuperintendent, new DateOnly(2026, 10, 20), new TimeOnly(10, 0), new TimeOnly(12, 0),
                "Exam Hall A", "Paper setter & chief examiner"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/faculty/{alan.Id}/performance",
            new CreateFacultyPerformanceRecordRequest(
                null, ay1.Id, PerformanceRecordType.AnnualAppraisal, "AY 2026-27",
                "Outstanding Research & Teaching", "Strong student feedback", 94m, 100m, "Exceeds Expectations",
                PerformanceReviewStatus.Finalized, new DateOnly(2026, 12, 1)),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // 7. Faculty Portal Workflows (Dashboard -> Roster -> Attendance -> Assignment & Grade -> Batch Marks -> SIS sync)
        var portalRes = await facultyClient.GetAsync("/api/v1/faculty-portal/dashboard");
        portalRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var portal = (await portalRes.Content.ReadFromJsonAsync<FacultyPortalDashboardDto>(JsonOptions))!;
        portal.HasLinkedFacultyProfile.ShouldBeTrue();
        portal.Overview!.AssignedSubjectsCount.ShouldBe(1);
        portal.AssignedClasses.Count.ShouldBe(1);
        portal.ExamResponsibilities.Count.ShouldBe(1);
        portal.LeaveRequests.Count.ShouldBe(1);

        var roster = await facultyClient.GetFromJsonAsync<List<FacultyStudentListItemDto>>(
            $"/api/v1/faculty-portal/subjects/{subject.Id}/students?semesterId={sem1.Id}&sectionId={section.Id}",
            JsonOptions);
        roster!.Count.ShouldBe(1);
        roster[0].StudentId.ShouldBe(student.Id);

        // Record 1 Absent + 1 Present session -> Student attendance recalculates to 50.0%
        (await facultyClient.PostAsJsonAsync(
            "/api/v1/faculty-portal/attendance-sessions",
            new SubmitClassAttendanceRequest(
                null, ay1.Id, sem1.Id, subject.Id, section.Id,
                new DateOnly(2026, 9, 1), new TimeOnly(9, 0), new TimeOnly(10, 0),
                "Asymptotic Notation",
                [new FacultyClassAttendanceItemCommand(student.Id, StudentSessionAttendanceStatus.Absent, "Missed class")]),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await facultyClient.PostAsJsonAsync(
            "/api/v1/faculty-portal/attendance-sessions",
            new SubmitClassAttendanceRequest(
                null, ay1.Id, sem1.Id, subject.Id, section.Id,
                new DateOnly(2026, 9, 2), new TimeOnly(9, 0), new TimeOnly(10, 0),
                "Divide and Conquer",
                [new FacultyClassAttendanceItemCommand(student.Id, StudentSessionAttendanceStatus.Present, null)]),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Publish class assignment to roster & grade it
        var createAsgRes = await facultyClient.PostAsJsonAsync(
            "/api/v1/faculty-portal/assignments",
            new CreateClassAssignmentRequest(null, sem1.Id, subject.Id, section.Id, "Algorithms", "Recurrence Relations", "Solve Master Theorem problems", DateTimeOffset.UtcNow.AddDays(7), 100m),
            JsonOptions);
        createAsgRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdAsgs = (await createAsgRes.Content.ReadFromJsonAsync<List<FacultyStudentAssignmentDto>>(JsonOptions))!;
        createdAsgs.Count.ShouldBe(1);

        var gradeRes = await facultyClient.PutAsJsonAsync(
            $"/api/v1/faculty-portal/assignments/{createdAsgs[0].AssignmentId}/grade",
            new { collegeId = (Guid?)null, score = 96m, feedback = "Clean mathematical proofs" },
            JsonOptions);
        gradeRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Enter final marks -> verify SIS Student CGPA & Credits Earned & Attendance updated
        var marksRes = await facultyClient.PostAsJsonAsync(
            "/api/v1/faculty-portal/marks-entry",
            new BatchMarksEntryRequest(null, [new BatchMarksEntryItemCommand(crsReg.Id, RegistrationStatus.Completed, 38m, 58m, "A+", 9.6m)]),
            JsonOptions);
        marksRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var updatedStudent = (await clientA.GetFromJsonAsync<StudentDetailDto>($"/api/v1/students/{student.Id}", JsonOptions))!;
        updatedStudent.AttendancePercentage.ShouldBe(50m);
        updatedStudent.CumulativeGpa.ShouldBe(9.6m);
        updatedStudent.TotalCreditsEarned.ShouldBe(4m);

        // 8. Faculty Reports & Excel Export
        var report = await clientA.GetFromJsonAsync<FacultyReportDto>("/api/v1/faculty/reports", JsonOptions);
        report!.TotalFaculty.ShouldBe(2);
        report.ActiveFaculty.ShouldBe(2);
        report.AveragePerformanceScore.ShouldBe(94m);

        var exportRes = await clientA.GetAsync("/api/v1/faculty/reports/export");
        exportRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        exportRes.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        var token = string.Empty;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters()
                .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null)
                .OrderByDescending(i => i.CreatedAtUtc)
                .FirstAsync();

            var rawToken = Guid.NewGuid().ToString("N");
            var hash = CollegeERP.Infrastructure.Identity.Services.IdentityHelpers.HashToken(rawToken);
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!.SetValue(inv, hash);
            await db.SaveChangesAsync();
            token = rawToken;
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(token, "User", "Account", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password, false));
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
