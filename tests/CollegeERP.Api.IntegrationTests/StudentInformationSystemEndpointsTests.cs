using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class StudentInformationSystemEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public StudentInformationSystemEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndStudentLifecycle_PortalSelfServiceAndTenantIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("sis.super@collegeerp.edu", "PhaseSix", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        // Provision Tenant A & Tenant B
        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SISA", "sis-alpha", "SIS Alpha University", "SAU",
                "Alpha Owner", "owner.sisa@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.sisa@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var collegeB = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SISB", "sis-beta", "SIS Beta Institute", "SBI",
                "Beta Owner", "owner.sisb@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.sisb@beta.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var clientA = await ActivateAndLoginTenantUserAsync("owner.sisa@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.sisb@beta.edu", "BetaStrong!2026");

        // 1. Setup Academic Structure in College A
        var ay1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var ay2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2027-28", "AY 2027-28", new DateOnly(2027, 8, 1), new DateOnly(2028, 6, 30), false, AcademicPeriodStatus.Planned),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay1.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, null, "CSE", "Computer Science", "CS", "Dr. Hopper", null, null, null),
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

        var branch2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSCY", "Cyber Security", "CY", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var subject = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS101", "Data Structures", SubjectType.Theory, 4m, 100, 40, 5, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        // 2. Create Student & Invite Portal User Account
        var createStudentRes = await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-01", "Maya", null, "Patel",
                "maya.patel@alpha.edu", "555-8801",
                new DateOnly(2006, 3, 18), StudentGender.Female, "B+", "Domestic", "General",
                "12 Scholar St", null, "Boston", "MA", "USA", "02115",
                null, dept.Id, prog.Id, course.Id, branch.Id, ay1.Id, sem1.Id, null,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions);
        createStudentRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var student = (await createStudentRes.Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;
        student.StudentIdNumber.ShouldStartWith("STU-2026-");

        // Invite student user with Student role & link to SIS Student profile
        Guid studentRoleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var normStudent = SystemRoles.Student.ToUpperInvariant();
            studentRoleId = await db.Roles
                .Where(r => r.TenantId == null && r.NormalizedName == normStudent)
                .Select(r => r.Id)
                .FirstAsync();
        }

        var inviteRes = await clientA.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest("maya.patel@alpha.edu", "Maya", "Patel", studentRoleId),
            JsonOptions);
        inviteRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var studentClient = await ActivateAndLoginTenantUserAsync("maya.patel@alpha.edu", "MayaStrong!2026");

        Guid mayaUserId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            mayaUserId = await db.Users.IgnoreQueryFilters()
                .Where(u => u.Email == "maya.patel@alpha.edu")
                .Select(u => u.Id)
                .FirstAsync();
        }

        var linkRes = await clientA.PutAsJsonAsync(
            $"/api/v1/students/{student.Id}/link-user",
            new LinkStudentUserRequest(null, mayaUserId),
            JsonOptions);
        linkRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 3. Tenant Isolation: Tenant B must NOT read Student from Tenant A
        var crossTenantGet = await clientB.GetAsync($"/api/v1/students/{student.Id}");
        crossTenantGet.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // 4. Guardians, Emergency Contact, Academic History, Document & ID Card
        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/guardians",
            new UpsertStudentGuardianRequest(null, null, "Rohan Patel", GuardianRelationship.Father, "555-8802", "rohan@patel.org", "Engineer", "Boston", true, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/emergency-contacts",
            new UpsertStudentEmergencyContactRequest(null, null, "Anita Patel", "Mother", "555-8803", null, null, null, 1),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/academic-history",
            new UpsertStudentAcademicHistoryRequest(null, null, "High School", "Boston Latin", "State Board", 2026, 95.4m, "Distinction", "HS-9921", null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var docContent = new MultipartFormDataContent();
        docContent.Add(new StringContent("Identity"), "documentCategory");
        docContent.Add(new StringContent("Passport Scan"), "documentName");
        docContent.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("PDF-DATA")), "file", "passport.pdf");
        var uploadRes = await clientA.PostAsync($"/api/v1/students/{student.Id}/documents", docContent);
        uploadRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var idCardRes = await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/id-cards",
            new IssueStudentIdCardRequest(null, null, "Initial ID Card"),
            JsonOptions);
        idCardRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // 5. Semester & Course Registration + Academics -> Standing auto-recalculation
        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/semester-registrations",
            new CreateSemesterRegistrationRequest(null, ay1.Id, sem1.Id, null, 1, "Term 1"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var crsRegRes = await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/course-registrations",
            new CreateCourseRegistrationRequest(null, ay1.Id, sem1.Id, subject.Id, null, false),
            JsonOptions);
        crsRegRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var crsReg = (await crsRegRes.Content.ReadFromJsonAsync<StudentCourseRegistrationDto>(JsonOptions))!;

        (await clientA.PutAsJsonAsync(
            $"/api/v1/students/course-registrations/{crsReg.Id}/academics",
            new UpdateCourseAcademicsRequest(null, RegistrationStatus.Completed, 92.5m, 36m, 55m, "A+", 9.5m),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 6. Campus Services, Timetable, Exams, Assignment, Fees, Library & Certificate
        (await clientA.PutAsJsonAsync(
            $"/api/v1/students/{student.Id}/campus-services",
            new UpdateStudentCampusServicesRequest(
                null, true, "North Hall", "NH-204", "B", "Mr. Roberts", "555-7700", "Paid",
                true, "Route 4 - Downtown", "BUS-14", "Main Square", "07:45", "Sam Lee", "555-7711", "PASS-2026-14"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync(
            "/api/v1/student-portal/timetable",
            new CreateTimetableEntryRequest(null, course.Id, branch.Id, null, sem1.Id, subject.Id, "Data Structures", "Prof. Ada", "Hall A1", DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), "Lecture"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync(
            "/api/v1/student-portal/exams",
            new CreateExamScheduleRequest(null, course.Id, sem1.Id, subject.Id, "Mid-Term", "Data Structures", "Midterm", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), new TimeOnly(10, 0), new TimeOnly(12, 0), "Exam Hall 1", "S-14", 100m),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var asgRes = await clientA.PostAsJsonAsync(
            $"/api/v1/student-portal/students/{student.Id}/assignments",
            new CreateAssignmentRequest(null, subject.Id, "Data Structures", "AVL Trees Lab", "Implement self-balancing AVL tree", DateTimeOffset.UtcNow.AddDays(5), 100m),
            JsonOptions);
        asgRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var assignment = (await asgRes.Content.ReadFromJsonAsync<StudentAssignmentDto>(JsonOptions))!;

        var feeRes = await clientA.PostAsJsonAsync(
            $"/api/v1/student-portal/students/{student.Id}/fees",
            new CreateFeeItemRequest(null, ay1.Id, sem1.Id, "TUI-2026", "Fall Tuition", "Tuition", 1200m, "USD", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15))),
            JsonOptions);
        feeRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var fee = (await feeRes.Content.ReadFromJsonAsync<StudentFeeItemDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/student-portal/students/{student.Id}/fee-payments",
            new RecordFeePaymentRequest(null, fee.Id, 500m, "Online", "TXN-SIS-001", "Installment 1"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/student-portal/students/{student.Id}/library-loans",
            new CreateLibraryLoanRequest(null, "BK-CLRS", "Introduction to Algorithms", "Cormen et al.", "978-0262046305", null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/certificates",
            new IssueStudentCertificateRequest(null, CertificateType.Bonafide, "Bonafide Certificate", "Bank Account Opening", null, null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // 7. Student Self-Service Portal Verification & Privilege Isolation
        // Student must be blocked from staff directory endpoint (403)
        var forbiddenDirectory = await studentClient.GetAsync("/api/v1/students");
        forbiddenDirectory.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var portalRes = await studentClient.GetAsync("/api/v1/student-portal/dashboard");
        portalRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var portal = (await portalRes.Content.ReadFromJsonAsync<StudentPortalDashboardDto>(JsonOptions))!;

        portal.HasLinkedStudentProfile.ShouldBeTrue();
        portal.Overview!.StudentIdNumber.ShouldBe(student.StudentIdNumber);
        portal.Overview.CumulativeGpa.ShouldBe(9.5m);
        portal.Overview.AttendancePercentage.ShouldBe(92.5m);
        portal.Overview.PendingFeeBalance.ShouldBe(700m);
        portal.Timetable.Count.ShouldBe(1);
        portal.ExamSchedules.Count.ShouldBe(1);
        portal.Assignments.Count.ShouldBe(1);
        portal.LibraryLoans.Count.ShouldBe(1);
        portal.Certificates.Count.ShouldBe(1);
        portal.Hostel!.IsHostelResident.ShouldBeTrue();
        portal.Transport!.UsesTransport.ShouldBeTrue();

        // Student submits assignment & support request & updates phone
        var subAsgRes = await studentClient.PostAsJsonAsync(
            $"/api/v1/student-portal/assignments/{assignment.Id}/submit",
            new SubmitAssignmentRequest(null, "Submitted solution link"),
            JsonOptions);
        subAsgRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var selfReqRes = await studentClient.PostAsJsonAsync(
            "/api/v1/student-portal/requests",
            new CreateStudentRequestCommand(null, StudentRequestCategory.Transcript, StudentRequestPriority.High, "Need Official Transcript", "For summer fellowship"),
            JsonOptions);
        selfReqRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // 8. Admin Lifecycle Transitions: Promote -> Branch Transfer -> Suspend -> Reinstate
        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/promote",
            new PromoteStudentRequest(null, ay2.Id, null, null, 2, "Promoted to Year 2"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var transferRes = await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/transfer-branch",
            new TransferBranchRequest(null, dept.Id, course.Id, branch2.Id, null, "Student opted for Cyber Security track"),
            JsonOptions);
        transferRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var transferred = (await transferRes.Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;
        transferred.BranchId.ShouldBe(branch2.Id);
        transferred.CurrentYearOfStudy.ShouldBe(2);

        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/suspend",
            new SuspendStudentRequest(null, "Temporary administrative review", null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var reinstatedRes = await clientA.PostAsJsonAsync(
            $"/api/v1/students/{student.Id}/reinstate",
            new ReinstateStudentRequest(null, "Review cleared"),
            JsonOptions);
        reinstatedRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await reinstatedRes.Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!.Status.ShouldBe(StudentStatus.Active);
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
