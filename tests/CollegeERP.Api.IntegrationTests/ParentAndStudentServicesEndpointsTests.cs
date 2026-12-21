using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Services.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Services;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class ParentAndStudentServicesEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public ParentAndStudentServicesEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ParentPortalAndStudentServices_SupportsLinkedChildrenPaymentsApprovalChainsAuditTrailsQrVerificationAndTenantIsolation()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("srv15.super@collegeerp.edu", "PhaseFifteen", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SRV15A", "srv15-alpha", "Services Alpha College", "SAC",
                "Alpha Owner", "owner.srv15a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.srv15a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "SRV15B", "srv15-beta", "Services Beta College", "SBC",
                "Beta Owner", "owner.srv15b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.srv15b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using var alphaClient = await ActivateAndLoginTenantUserAsync("owner.srv15a@alpha.edu", "AlphaOwner!2026");
        using var betaClient = await ActivateAndLoginTenantUserAsync("owner.srv15b@beta.edu", "BetaOwner!2026");

        // Setup course, academic year, semester & student in College Alpha
        var campusA = collegeA.Campuses.First();
        var dept = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Knuth", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "CS15", "B.Tech CS", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var year = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, year.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var student = (await (await alphaClient.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "STU15-001", "Leo", null, "Vance",
                "leo.vance15@alpha.edu", "+15553001", new DateOnly(2005, 5, 10),
                StudentGender.Male, "A+", "Domestic", "General", "10 Campus Rd", null,
                "Boston", "MA", "USA", "02115", campusA.Id, dept.Id, prog.Id, course.Id,
                null, year.Id, sem.Id, null, 1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // Add student fee item to verify parent fee payment workflow
        var feeItem = (await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-portal/students/{student.Id}/fees",
            new CreateFeeItemRequest(null, year.Id, sem.Id, "TUITION-15", "Fall Tuition Fee", "Tuition", 1200m, "USD", new DateOnly(2026, 12, 31)),
            JsonOptions)).Content.ReadFromJsonAsync<StudentFeeItemDto>(JsonOptions))!;

        // Invite and log in a dedicated Parent user
        Guid parentRoleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var normParent = SystemRoles.Parent.ToUpperInvariant();
            parentRoleId = await db.Roles
                .Where(r => r.TenantId == null && r.NormalizedName == normParent)
                .Select(r => r.Id)
                .FirstAsync();
        }

        var inviteRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest("parent.vance15@alpha.edu", "Elena", "Vance", parentRoleId),
            JsonOptions);
        inviteRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var parentClient = await ActivateAndLoginTenantUserAsync("parent.vance15@alpha.edu", "ParentPass!2026");

        // Link parent to student via ParentPortal Manage endpoint
        var linkRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/parent-portal/links",
            new LinkParentStudentRequest(null, null, "parent.vance15@alpha.edu", "Elena Vance", student.Id, "Mother", true, true, true),
            JsonOptions);
        linkRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Parent loads dashboard -> verifies student profile & fee dues
        var parentDash = await parentClient.GetFromJsonAsync<ParentPortalDashboardDto>("/api/v1/parent-portal/dashboard", JsonOptions);
        parentDash!.HasLinkedStudents.ShouldBeTrue();
        parentDash.ActiveStudent!.StudentId.ShouldBe(student.Id);
        parentDash.TotalOutstandingFees.ShouldBe(1200m);

        // Parent pays fee via ParentPortal
        var receipt = await (await parentClient.PostAsJsonAsync(
            "/api/v1/parent-portal/payments",
            new { studentId = student.Id, studentFeeItemId = feeItem.Id, amount = 500m, paymentMethodSummary = "Hosted Online Checkout", idempotencyKey = "PAR-PAY-15" },
            JsonOptions)).Content.ReadFromJsonAsync<ParentFeePaymentReceiptDto>(JsonOptions);
        receipt!.AmountPaid.ShouldBe(500m);
        receipt.RemainingStudentBalance.ShouldBe(700m);

        // Parent sends message + requests meeting, Faculty/Admin replies & confirms
        var msg = await (await parentClient.PostAsJsonAsync(
            "/api/v1/parent-portal/messages",
            new { studentId = student.Id, facultyName = "Prof. Ada", subject = "Midterm Progress", messageBody = "How is Leo performing?" },
            JsonOptions)).Content.ReadFromJsonAsync<ParentFacultyMessageDto>(JsonOptions);
        msg!.Status.ShouldBe(ParentCommunicationStatus.Open);

        var repliedMsg = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/parent-portal/messages/{msg.Id}/reply",
            new ReplyParentFacultyMessageRequest(null, "Doing great in algorithms!", true),
            JsonOptions)).Content.ReadFromJsonAsync<ParentFacultyMessageDto>(JsonOptions);
        repliedMsg!.Status.ShouldBe(ParentCommunicationStatus.Resolved);

        var meeting = await (await parentClient.PostAsJsonAsync(
            "/api/v1/parent-portal/meetings",
            new { studentId = student.Id, facultyName = "Prof. Ada", topic = "Study Plan", notes = "Afternoon preferred", preferredDateTimeUtc = DateTimeOffset.UtcNow.AddDays(2), meetingMode = "Virtual Video Call" },
            JsonOptions)).Content.ReadFromJsonAsync<ParentMeetingRequestDto>(JsonOptions);
        var confirmedMtg = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/parent-portal/meetings/{meeting!.Id}/respond",
            new RespondParentMeetingRequest(null, ParentMeetingStatus.Confirmed, null, "https://meet.alpha.edu/ptm15", "Confirmed"),
            JsonOptions)).Content.ReadFromJsonAsync<ParentMeetingRequestDto>(JsonOptions);
        confirmedMtg!.Status.ShouldBe(ParentMeetingStatus.Confirmed);

        // STUDENT SERVICES: Configure 2-stage chain -> Submit Bonafide request -> Sequential approvals + Document Verification -> Audit Logs -> QR Certificate Issuance & Public Verification
        var chainRes = await alphaClient.PostAsJsonAsync(
            "/api/v1/student-services/approval-chains",
            new UpsertServiceApprovalChainRequest(
                null, "BONAFIDE_2STAGE", "2-Stage Bonafide Workflow", StudentServiceType.BonafideCertificate,
                "Mentor check + Registrar seal", true, true,
                [
                    new ServiceApprovalChainStepInput(1, "Advisor Check", "Faculty", "Department", 24),
                    new ServiceApprovalChainStepInput(2, "Registrar Sign-off", "CollegeAdmin", "Registrar Office", 24)
                ]),
            JsonOptions);
        chainRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var req = await (await parentClient.PostAsJsonAsync(
            "/api/v1/student-services/requests",
            new CreateStudentServiceRequest(
                null, student.Id, StudentServiceType.BonafideCertificate, null,
                "Passport Renewal", "Required for embassy appointment", "Passport Office", "StudentIdScan.pdf", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentServiceRequestDto>(JsonOptions);
        req!.Status.ShouldBe(ServiceRequestStatus.InReview);
        req.TotalSteps.ShouldBe(2);

        // Out-of-order approval (step 2 before step 1) must be rejected (409 Conflict)
        var skipStep = await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/requests/{req.Id}/decide",
            new DecideServiceRequestStepCommand(null, 2, ApprovalStepDecision.Approved, "Skip attempt"),
            JsonOptions);
        skipStep.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Approve Step 1 -> Step 2 -> Verify Doc -> Issue QR Certificate
        await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/requests/{req.Id}/decide",
            new DecideServiceRequestStepCommand(null, 1, ApprovalStepDecision.Approved, "Mentor verified"),
            JsonOptions);
        var afterStep2 = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/requests/{req.Id}/decide",
            new DecideServiceRequestStepCommand(null, 2, ApprovalStepDecision.Approved, "Registrar approved"),
            JsonOptions)).Content.ReadFromJsonAsync<StudentServiceRequestDto>(JsonOptions);
        afterStep2!.Status.ShouldBe(ServiceRequestStatus.Approved);

        var afterVerify = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/requests/{req.Id}/verify-document",
            new VerifyServiceDocumentCommand(null, true, "Original ID card matched"),
            JsonOptions)).Content.ReadFromJsonAsync<StudentServiceRequestDto>(JsonOptions);
        afterVerify!.VerificationStatus.ShouldBe(DocumentVerificationStatus.Verified);

        var cert = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/requests/{req.Id}/issue-certificate",
            new IssueVerifiableCertificateCommand(null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<VerifiableCertificateDto>(JsonOptions);
        cert!.IntegrityValid.ShouldBeTrue();
        cert.VerificationCode.ShouldStartWith("QR-");

        // Public anonymous QR verification endpoint (no auth client!)
        using var anonClient = _factory.CreateClient();
        var publicVerify = await anonClient.GetFromJsonAsync<PublicCertificateVerificationDto>(
            $"/api/v1/student-services/certificates/verify/{cert.VerificationCode}", JsonOptions);
        publicVerify!.Found.ShouldBeTrue();
        publicVerify.IsValid.ShouldBeTrue();
        publicVerify.StatusLabel.ShouldBe("Verified");
        publicVerify.StudentFullName.ShouldBe("Leo Vance");

        // Immutable Audit Trail check
        var auditLogs = await alphaClient.GetFromJsonAsync<List<ServiceApprovalAuditLogDto>>(
            $"/api/v1/student-services/audit-logs?serviceRequestId={req.Id}", JsonOptions);
        auditLogs!.Count.ShouldBeGreaterThanOrEqualTo(5);

        // Grievances & Helpdesk Tickets
        var grievance = await (await parentClient.PostAsJsonAsync(
            "/api/v1/student-services/grievances",
            new CreateGrievanceRequest(null, student.Id, false, GrievanceCategory.Transport, GrievancePriority.High, "Bus Delay", "Route 4 delayed by 30m"),
            JsonOptions)).Content.ReadFromJsonAsync<StudentGrievanceDto>(JsonOptions);
        var updatedGrievance = await (await alphaClient.PutAsJsonAsync(
            $"/api/v1/student-services/grievances/{grievance!.Id}",
            new UpdateGrievanceRequest(null, GrievanceStatus.Resolved, "Transport Lead", false, "Added backup shuttle"),
            JsonOptions)).Content.ReadFromJsonAsync<StudentGrievanceDto>(JsonOptions);
        updatedGrievance!.Status.ShouldBe(GrievanceStatus.Resolved);

        var ticket = await (await parentClient.PostAsJsonAsync(
            "/api/v1/student-services/tickets",
            new CreateHelpdeskTicketRequest(null, student.Id, HelpdeskTicketCategory.IdCard, GrievancePriority.Medium, "RFID Reissue", "Damaged badge"),
            JsonOptions)).Content.ReadFromJsonAsync<HelpdeskTicketDto>(JsonOptions);
        var commented = await (await alphaClient.PostAsJsonAsync(
            $"/api/v1/student-services/tickets/{ticket!.Id}/comments",
            new AddHelpdeskCommentRequest(null, "Collect replacement tomorrow", false),
            JsonOptions)).Content.ReadFromJsonAsync<HelpdeskTicketDto>(JsonOptions);
        commented!.Status.ShouldBe(HelpdeskTicketStatus.InProgress);

        // Strict Tenant Isolation: Beta College cannot view or revoke Alpha's requests/certificates
        var betaReqs = await betaClient.GetFromJsonAsync<List<StudentServiceRequestDto>>("/api/v1/student-services/requests", JsonOptions);
        betaReqs!.ShouldNotContain(r => r.Id == req.Id);

        var crossRevoke = await betaClient.PostAsJsonAsync(
            $"/api/v1/student-services/certificates/{cert.Id}/revoke",
            new RevokeCertificateCommand(null, "Cross-tenant attempt"),
            JsonOptions);
        crossRevoke.StatusCode.ShouldBe(HttpStatusCode.NotFound);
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
