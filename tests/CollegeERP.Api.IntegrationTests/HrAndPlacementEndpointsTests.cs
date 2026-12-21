using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Placement.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Hr;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Placement;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class HrAndPlacementEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public HrAndPlacementEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndHrAndPlacement_ConfigurablePayrollStatutoryExitsPlacementEligibilityAndTenantIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("hr13.super@collegeerp.edu", "PhaseThirteen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "HR13A", "hr13-alpha", "Career Alpha University", "CAU",
                "Alpha Owner", "owner.hr13a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.hr13a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "HR13B", "hr13-beta", "Career Beta Institute", "CBI",
                "Beta Owner", "owner.hr13b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.hr13b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var staffClient = await ActivateAndLoginTenantUserAsync("owner.hr13a@alpha.edu", "AlphaStrong!2026");
        var betaClient = await ActivateAndLoginTenantUserAsync("owner.hr13b@beta.edu", "BetaStrong!2026");

        // Setup Campus, Academic Structure, and Student
        var campusA = collegeA.Campuses.First();
        var building = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "HB-1", "Career Block", 3, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var room = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "HR-101", "Room 101", 1, ClassroomType.LectureHall, 60, false, false, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var ay = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Knuth", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "BTCS", "B.Tech CS", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSWE", "Software Engineering", "SE", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var section = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Knuth", room.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var student = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "PLC-101", "Ada", null, "Lovelace", "ada.lovelace@alpha.edu", "555-7901",
                new DateOnly(2005, 12, 10), StudentGender.Female, "A+", "Domestic", "General",
                "1 Analytical Engine Ln", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                4, "2023-2027", new DateOnly(2023, 8, 1), new DateOnly(2027, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // 1. HR: Designation, Salary Structure, Statutory Rules, Employee Onboarding, Docs, Attendance, Leave, Payroll, Exit
        var desig = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/designations",
            new CreateHrDesignationRequest(null, "ASSOC-PROF", "Associate Professor", "L4", 4000m, 9000m),
            JsonOptions)).Content.ReadFromJsonAsync<HrDesignationDto>(JsonOptions))!;

        var salaryStruct = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/payroll/salary-structures",
            new CreateSalaryStructureRequest(
                null,
                "FAC-PAY",
                "Faculty Compensation Plan",
                "Base + 20% Housing Allowance",
                [new SalaryComponentInput("Housing Allowance", SalaryComponentKind.Earning, SalaryComponentValueType.PercentageOfBase, 20m, true, 1)]),
            JsonOptions)).Content.ReadFromJsonAsync<SalaryStructureDto>(JsonOptions))!;

        (await staffClient.PutAsJsonAsync(
            "/api/v1/hr/payroll/configuration",
            new UpsertHrPayrollConfigurationRequest(null, "USD", PayrollPayFrequency.Monthly, 30, 28, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Configure custom progressive tax slab (0..30k: 0%, >30k: 10%) + employer 5% pension rule
        (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/payroll/statutory-rules",
            new CreateStatutoryRuleRequest(
                null,
                "CUSTOM-IT",
                "Configured Income Tax",
                StatutoryRuleCategory.IncomeTaxSlab,
                StatutoryCalculationMethod.ProgressiveSlab,
                StatutoryRuleParty.EmployeeDeduction,
                0m,
                0m,
                null,
                null,
                [new StatutoryTaxSlab(0m, 30000m, 0m, 0m), new StatutoryTaxSlab(30000m, null, 10m, 0m)],
                1),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/payroll/statutory-rules",
            new CreateStatutoryRuleRequest(
                null,
                "EMP-PENSION",
                "Configured Pension Contribution",
                StatutoryRuleCategory.Pension,
                StatutoryCalculationMethod.PercentageOfBase,
                StatutoryRuleParty.EmployerContribution,
                5m,
                0m,
                null,
                null,
                null,
                2),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var empRes = await staffClient.PostAsJsonAsync(
            "/api/v1/hr/employees",
            new OnboardEmployeeRequest(
                null, "EMP-1001", "Donald", "Knuth", "knuth@alpha.edu", "555-8200",
                new DateOnly(2026, 7, 1), HrEmploymentType.FullTime, dept.Id, desig.Id, null, salaryStruct.Id,
                5000m, 72000m, "USD", "First Bank", "****4421", "TAX-9912", null, null, true),
            JsonOptions);
        empRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var employee = (await empRes.Content.ReadFromJsonAsync<HrEmployeeDto>(JsonOptions))!;
        employee.Status.ShouldBe(HrEmploymentStatus.Active);

        // Upload & Download Employee Document
        using var empDocForm = new MultipartFormDataContent();
        empDocForm.Add(new StringContent("Contract"), "documentType");
        empDocForm.Add(new StringContent("Appointment Contract"), "title");
        var empDocBytes = Encoding.UTF8.GetBytes("Appointment letter PDF content");
        var empDocContent = new ByteArrayContent(empDocBytes);
        empDocContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        empDocForm.Add(empDocContent, "file", "contract.pdf");
        var docUploadRes = await staffClient.PostAsync($"/api/v1/hr/employees/{employee.Id}/documents", empDocForm);
        docUploadRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var uploadedDoc = (await docUploadRes.Content.ReadFromJsonAsync<HrEmployeeDocumentDto>(JsonOptions))!;
        var docDownloadRes = await staffClient.GetAsync($"/api/v1/hr/documents/{uploadedDoc.Id}/download");
        docDownloadRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Leave Policy + 2-Step Leave Approval
        var policy = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/leave-policies",
            new CreateHrLeavePolicyRequest(null, "ANN", "Annual Leave", 20m, 5m, true, 2, null),
            JsonOptions)).Content.ReadFromJsonAsync<HrLeavePolicyDto>(JsonOptions))!;

        var leaveReq = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/leave-requests",
            new CreateHrLeaveRequest(null, employee.Id, policy.Id, new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 11), "Academic conference"),
            JsonOptions)).Content.ReadFromJsonAsync<HrLeaveRequestDto>(JsonOptions))!;

        var step1 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/hr/leave-requests/{leaveReq.Id}/review",
            new ReviewHrLeaveRequest(null, true, "HOD endorsed"),
            JsonOptions)).Content.ReadFromJsonAsync<HrLeaveRequestDto>(JsonOptions))!;
        step1.Status.ShouldBe(HrLeaveRequestStatus.ManagerApproved);

        var step2 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/hr/leave-requests/{leaveReq.Id}/review",
            new ReviewHrLeaveRequest(null, true, "HR final approval"),
            JsonOptions)).Content.ReadFromJsonAsync<HrLeaveRequestDto>(JsonOptions))!;
        step2.Status.ShouldBe(HrLeaveRequestStatus.Approved);

        // Reimbursement + Attendance -> Process Payroll Run
        var claim = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/payroll/reimbursements",
            new CreateReimbursementClaimRequest(null, employee.Id, "Travel", new DateOnly(2026, 9, 5), 250m, "Conference flight"),
            JsonOptions)).Content.ReadFromJsonAsync<HrReimbursementClaimDto>(JsonOptions))!;

        (await staffClient.PostAsJsonAsync(
            $"/api/v1/hr/payroll/reimbursements/{claim.Id}/review",
            new ReviewReimbursementClaimRequest(null, true, "Receipt verified"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/attendance",
            new RecordHrAttendanceRequest(null, employee.Id, new DateOnly(2026, 9, 15), HrAttendanceStatus.Present, null, null, 8m, 0m, "Present"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var run = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/payroll/runs",
            new ProcessPayrollRunRequest(null, 2026, 9),
            JsonOptions)).Content.ReadFromJsonAsync<HrPayrollRunDto>(JsonOptions))!;
        run.TotalEmployees.ShouldBe(1);

        var slips = await staffClient.GetFromJsonAsync<List<HrPayslipDto>>($"/api/v1/hr/payroll/payslips?payrollRunId={run.Id}", JsonOptions);
        slips!.Count.ShouldBe(1);
        // Base 5000 + Housing 20% (1000) = 6000 gross => annual 72000 => tax above 30k at 10% = 4200/12 = 350 tax deduction + 250 reimbursement => Net = 6000 + 250 - 350 = 5900
        slips[0].GrossEarnings.ShouldBe(6000m);
        slips[0].ApprovedReimbursementsAmount.ShouldBe(250m);
        slips[0].StatutoryDeductions.ShouldBe(350m);
        slips[0].EmployerContributions.ShouldBe(250m);
        slips[0].NetPay.ShouldBe(5900m);

        (await staffClient.PostAsync($"/api/v1/hr/payroll/runs/{run.Id}/approve", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await staffClient.PostAsync($"/api/v1/hr/payroll/runs/{run.Id}/pay", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Exit workflow & Clearances
        var exit = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/hr/exits",
            new CreateHrExitRequest(null, employee.Id, new DateOnly(2026, 9, 25), new DateOnly(2026, 10, 25), HrExitType.Resignation, "Sabbatical"),
            JsonOptions)).Content.ReadFromJsonAsync<HrExitRequestDto>(JsonOptions))!;

        (await staffClient.PostAsJsonAsync(
            $"/api/v1/hr/exits/{exit.Id}/approve",
            new ApproveHrExitRequest(null, new DateOnly(2026, 10, 25)),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var exitDone = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/hr/exits/{exit.Id}/clearances",
            new UpdateHrExitClearanceRequest(null, true, true, true, true, 5900m, "Finalized", true),
            JsonOptions)).Content.ReadFromJsonAsync<HrExitRequestDto>(JsonOptions))!;
        exitDone.Status.ShouldBe(HrExitStatus.Completed);

        var hrExport = await staffClient.GetAsync("/api/v1/hr/reports/export");
        hrExport.StatusCode.ShouldBe(HttpStatusCode.OK);
        hrExport.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        // 2. PLACEMENT: Company, Recruiter, Drive with Eligibility Check, Resume, Application, Interview, Offer, Internship, Alumni
        var company = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/companies",
            new CreatePlacementCompanyRequest(null, "ANALYTIC", "Analytical Engines Inc.", "Software & AI", "https://engines.example", "Boston", CompanyTier.Dream, "Leading compute company"),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementCompanyDto>(JsonOptions))!;

        var recruiter = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/placement/companies/{company.Id}/recruiters",
            new CreatePlacementRecruiterRequest(null, "Charles Babbage", "Lead University Recruiter", "cbabbage@engines.example", "555-9012", true),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementRecruiterDto>(JsonOptions))!;

        var drive = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/drives",
            new CreatePlacementDriveRequest(
                null, "AE-2027-SWE", company.Id, recruiter.Id, ay.Id,
                "Core Compiler Engineer", "Software Engineer", OpportunityType.FullTime, "Boston, MA",
                110000m, 140000m, "USD", DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(15),
                "Resume Screening,Technical Interview,HR Interview", 8.0m, 0, null, 3, false, "Full time compiler engineering"),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementDriveDto>(JsonOptions))!;

        // Initially student CumulativeGpa is 0.0 => Ineligible for MinCGPA 8.0
        var ineligibleCheck = await staffClient.GetFromJsonAsync<DriveEligibilityCheckDto>(
            $"/api/v1/placement/drives/{drive.Id}/eligibility?studentId={student.Id}", JsonOptions);
        ineligibleCheck!.IsEligible.ShouldBeFalse();

        // Update student GPA in DB (simulating published semester grades) => Eligible!
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var stEntity = await db.Students.IgnoreQueryFilters().FirstAsync(s => s.Id == student.Id);
            typeof(Student).GetProperty(nameof(Student.CumulativeGpa))!.SetValue(stEntity, 9.25m);
            await db.SaveChangesAsync();
        }

        var eligibleCheck = await staffClient.GetFromJsonAsync<DriveEligibilityCheckDto>(
            $"/api/v1/placement/drives/{drive.Id}/eligibility?studentId={student.Id}", JsonOptions);
        eligibleCheck!.IsEligible.ShouldBeTrue();

        // Upload student resume
        using var resumeForm = new MultipartFormDataContent();
        resumeForm.Add(new StringContent(student.Id.ToString()), "studentId");
        resumeForm.Add(new StringContent("Ada Compiler Resume"), "title");
        resumeForm.Add(new StringContent("Compilers,.NET,Algorithms"), "skillsCsv");
        resumeForm.Add(new StringContent("true"), "isDefault");
        var resContent = new ByteArrayContent(Encoding.UTF8.GetBytes("Ada Lovelace Resume PDF"));
        resContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        resumeForm.Add(resContent, "file", "ada-resume.pdf");
        var resumeRes = await staffClient.PostAsync("/api/v1/placement/resumes", resumeForm);
        resumeRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var resume = (await resumeRes.Content.ReadFromJsonAsync<StudentResumeDto>(JsonOptions))!;

        // Apply, Shortlist, Interview, Issue Offer & Accept
        var app = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/applications",
            new SubmitPlacementApplicationRequest(null, drive.Id, student.Id, resume.Id),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementApplicationDto>(JsonOptions))!;

        await staffClient.PostAsJsonAsync(
            $"/api/v1/placement/applications/{app.Id}/advance",
            new AdvancePlacementApplicationRequest(null, "Technical Interview", PlacementApplicationStatus.Shortlisted, "Top percentile coding"),
            JsonOptions);

        var interview = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/interviews",
            new ScheduleInterviewRequest(
                null, drive.Id, app.Id, "Technical Round 1", 1,
                DateTimeOffset.UtcNow.AddDays(2), DateTimeOffset.UtcNow.AddDays(2).AddHours(1),
                InterviewMode.VideoCall, "https://meet.engines.example/ada", "Charles Babbage"),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementInterviewScheduleDto>(JsonOptions))!;

        (await staffClient.PostAsJsonAsync(
            $"/api/v1/placement/interviews/{interview.Id}/outcome",
            new RecordInterviewOutcomeRequest(null, InterviewOutcome.Passed, 96m, "Outstanding systems design"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var offer = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/offers",
            new IssueOfferLetterRequest(null, app.Id, "Core Compiler Engineer", 132000m, "USD", new DateOnly(2027, 6, 15), new DateOnly(2027, 1, 15), "Welcome aboard"),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementOfferLetterDto>(JsonOptions))!;

        var acceptedOffer = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/placement/offers/{offer.Id}/respond",
            new RespondOfferLetterRequest(null, true, "Thrilled to accept!"),
            JsonOptions)).Content.ReadFromJsonAsync<PlacementOfferLetterDto>(JsonOptions))!;
        acceptedOffer.Status.ShouldBe(OfferLetterStatus.Accepted);

        // Internship & Alumni tracking + CurrentEmployer sync
        (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/internships",
            new CreateStudentInternshipRequest(null, student.Id, company.Id, company.Name, "Summer Systems Intern", new DateOnly(2026, 5, 15), new DateOnly(2026, 8, 15), 4500m, "USD", "Dr. Knuth", "Charles Babbage"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await staffClient.PostAsJsonAsync(
            "/api/v1/placement/alumni",
            new CreateAlumniPlacementRequest(null, student.Id, 2027, company.Name, "Core Compiler Engineer", "Boston", 132000m, "USD", new DateOnly(2027, 6, 15), true, false, null, null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var studentAfterAlumni = await staffClient.GetFromJsonAsync<StudentDetailDto>($"/api/v1/students/{student.Id}", JsonOptions);
        studentAfterAlumni!.Status.ShouldBe(StudentStatus.Alumni);
        studentAfterAlumni.CurrentEmployer.ShouldBe(company.Name);

        var stats = await staffClient.GetFromJsonAsync<PlacementStatisticsDto>("/api/v1/placement/statistics", JsonOptions);
        stats!.OffersAcceptedCount.ShouldBe(1);
        stats.HighestPackageCtc.ShouldBe(132000m);

        var statsExport = await staffClient.GetAsync("/api/v1/placement/statistics/export");
        statsExport.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 3. TENANT ISOLATION: College B sees empty lists and gets 404 when attempting cross-tenant updates
        (await betaClient.GetFromJsonAsync<List<HrEmployeeDto>>("/api/v1/hr/employees", JsonOptions))!.ShouldBeEmpty();
        (await betaClient.GetFromJsonAsync<List<PlacementCompanyDto>>("/api/v1/placement/companies", JsonOptions))!.ShouldBeEmpty();
        (await betaClient.GetFromJsonAsync<List<PlacementDriveDto>>("/api/v1/placement/drives", JsonOptions))!.ShouldBeEmpty();

        var crossTenantReview = await betaClient.PostAsJsonAsync(
            $"/api/v1/hr/leave-requests/{leaveReq.Id}/review",
            new ReviewHrLeaveRequest(null, false, "Cross tenant probe"),
            JsonOptions);
        crossTenantReview.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        string rawToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters()
                .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null)
                .OrderByDescending(i => i.CreatedAtUtc)
                .FirstAsync();

            rawToken = Guid.NewGuid().ToString("N");
            var hash = CollegeERP.Infrastructure.Identity.Services.IdentityHelpers.HashToken(rawToken);
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!.SetValue(inv, hash);
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawToken, "User", "Account", password));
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
