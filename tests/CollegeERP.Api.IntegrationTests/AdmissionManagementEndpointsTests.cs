using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Admissions.Services;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class AdmissionManagementEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public AdmissionManagementEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndAdmissionToEnrollmentWorkflow_PublicPortalMeritSeatsOffersReportsAndIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("adm5.super@collegeerp.edu", "PhaseFive", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        // Provision Tenant A & Tenant B
        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "AD5A", "admission-alpha", "Admission Alpha Institute", "AAI",
                "Alpha Owner", "owner.ad5a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.ad5a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var collegeB = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "AD5B", "admission-beta", "Admission Beta Institute", "ABI",
                "Beta Owner", "owner.ad5b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.ad5b@beta.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        var clientA = await ActivateAndLoginTenantUserAsync("owner.ad5a@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.ad5b@beta.edu", "BetaStrong!2026");

        // 1. Setup College A academic structure + Offer DocumentTemplate
        var ay = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "Academic Year 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var dept = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, null, "CSE", "Computer Science", "CS", "Dr. Alan", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "BTCS", "B.Tech Computer Science", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSAI", "Artificial Intelligence", "AI", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, null, "CSAI-1", "AI Batch 1", 60, "Prof. Turing", null),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var offerTplRes = await clientA.PostAsJsonAsync(
            "/api/v1/admin/document-templates",
            new UpsertDocumentTemplateRequest(
                null,
                "ADMISSION-OFFER",
                "Admission Offer Letter",
                DocumentTemplateCategory.Offer,
                "Admission Offer {{OfferNumber}} - {{CourseName}}",
                "Dear {{ApplicantName}}, congratulations on your seat in {{CourseName}} at {{CollegeName}}. {{FeeSummary}}.",
                "ApplicantName,CourseName,CollegeName,OfferNumber,FeeSummary"),
            JsonOptions);
        offerTplRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // 2. Setup Admission Cycle, Form Config, Quotas (General=1, OBC=1), Entrance Exam, Counseling Session
        var cycleRes = await clientA.PostAsJsonAsync(
            "/api/v1/admissions/cycles",
            new UpsertAdmissionCycleRequest(
                null,
                ay.Id,
                "FALL26",
                "Fall 2026 Undergraduate Admissions",
                "Apply online for B.Tech Computer Science & Engineering.",
                new DateOnly(2026, 4, 1),
                new DateOnly(2026, 8, 31),
                50m,
                500m,
                "USD",
                65m,
                true,
                true,
                null,
                "ALP",
                true,
                true),
            JsonOptions);
        cycleRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var cycle = (await cycleRes.Content.ReadFromJsonAsync<AdmissionCycleDto>(JsonOptions))!;

        var formCfgRes = await clientA.PutAsJsonAsync(
            "/api/v1/admissions/form-configs",
            new
            {
                admissionCycleId = cycle.Id,
                name = "B.Tech 2026 Application Form",
                fields = new[]
                {
                    new AdmissionFormFieldSpecDto("sop", "Statement of Purpose", "textarea", true, "Why CS?", null)
                },
                requiredDocuments = new[]
                {
                    new AdmissionRequiredDocumentSpecDto("TRANSCRIPT", "Marksheet PDF", true, ".pdf,.jpg,.png", 5)
                },
                instructions = "Upload clear scans.",
                isActive = true
            },
            JsonOptions);
        formCfgRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 1 General seat + 1 OBC seat
        (await clientA.PostAsJsonAsync("/api/v1/admissions/quota-rules",
            new UpsertAdmissionQuotaRuleRequest(null, cycle.Id, course.Id, branch.Id, ReservationCategory.General, 1, 50m, 65m, 40m, null, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        (await clientA.PostAsJsonAsync("/api/v1/admissions/quota-rules",
            new UpsertAdmissionQuotaRuleRequest(null, cycle.Id, course.Id, branch.Id, ReservationCategory.OBC, 1, 27m, 60m, 35m, null, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var exam = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admissions/entrance-exams",
            new UpsertEntranceExamRequest(null, cycle.Id, course.Id, "AEE26", "Alpha Engineering Entrance 2026", new DateOnly(2026, 6, 15), "10:00", 120, "Main Hall", 100m, 40m, 40m, EntranceExamStatus.Completed, null),
            JsonOptions)).Content.ReadFromJsonAsync<EntranceExamDto>(JsonOptions))!;

        var session = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admissions/counseling-sessions",
            new UpsertCounselingSessionRequest(null, cycle.Id, "Round 1 Counseling", new DateOnly(2026, 7, 10), "09:30", "16:30", "Room 204", "Dr. Rao", 10, CounselingSessionStatus.Open, null),
            JsonOptions)).Content.ReadFromJsonAsync<CounselingSessionDto>(JsonOptions))!;

        // 3. Public Portal: Anonymous user checks announcements, loads portal, submits 2 General applications
        using var anonClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(anonClient);

        var announcements = await anonClient.GetFromJsonAsync<List<PublicCollegeAnnouncementDto>>("/api/v1/public/admissions/colleges", JsonOptions);
        announcements.ShouldNotBeNull();
        announcements.ShouldContain(a => a.Slug == "admission-alpha");

        var portal = await anonClient.GetFromJsonAsync<PublicCollegePortalDto>("/api/v1/public/admissions/colleges/admission-alpha", JsonOptions);
        portal.ShouldNotBeNull();
        portal.OpenCycles.Count.ShouldBe(1);
        portal.OpenCycles[0].FormConfig.ShouldNotBeNull();

        var app1SubmitRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/colleges/admission-alpha/applications",
            new SubmitPublicApplicationRequest(
                cycle.Id, "Ada", "Lovelace", "ada@applicant.edu", "+1-555-1001", new DateOnly(2007, 5, 1),
                "Female", "10 Downing", "Boston", "MA", "USA", "Lord Byron", "+1-555-1002",
                ReservationCategory.General, "12th Grade", "Boston Prep", "IB", 92m, 2026,
                course.Id, branch.Id, null, null, new Dictionary<string, string> { ["sop"] = "Distributed AI research" }, true),
            JsonOptions);
        app1SubmitRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var app1Created = (await app1SubmitRes.Content.ReadFromJsonAsync<SubmitPublicApplicationResponse>(JsonOptions))!;
        app1Created.TrackingAccessCode.Length.ShouldBe(8);

        var app2SubmitRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/colleges/admission-alpha/applications",
            new SubmitPublicApplicationRequest(
                cycle.Id, "Grace", "Hopper", "grace@applicant.edu", "+1-555-2001", new DateOnly(2007, 8, 9),
                "Female", "20 Harbor", "Boston", "MA", "USA", null, null,
                ReservationCategory.General, "12th Grade", "Harbor Academy", "AP", 80m, 2026,
                course.Id, branch.Id, null, null, null, true),
            JsonOptions);
        app2SubmitRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var app2Created = (await app2SubmitRes.Content.ReadFromJsonAsync<SubmitPublicApplicationResponse>(JsonOptions))!;

        // 4. Anonymous document upload + trackingCode authorization enforcement + Application Fee payment
        using var docForm = new MultipartFormDataContent();
        docForm.Add(new StringContent(app1Created.TrackingAccessCode), "trackingAccessCode");
        docForm.Add(new StringContent("TRANSCRIPT"), "documentTypeCode");
        docForm.Add(new StringContent("Marksheet PDF"), "documentName");
        var pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4 sample transcript content");
        var pdfContent = new ByteArrayContent(pdfBytes);
        pdfContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        docForm.Add(pdfContent, "file", "marksheet.pdf");

        var uploadRes = await anonClient.PostAsync($"/api/v1/public/admissions/applications/{app1Created.ApplicationId}/documents", docForm);
        uploadRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var uploadedDoc = (await uploadRes.Content.ReadFromJsonAsync<AdmissionDocumentDto>(JsonOptions))!;

        // Download with valid tracking code succeeds, bad code fails 403
        var docOk = await anonClient.GetAsync($"/api/v1/public/admissions/applications/{app1Created.ApplicationId}/documents/{uploadedDoc.Id}/download?trackingAccessCode={app1Created.TrackingAccessCode}");
        docOk.StatusCode.ShouldBe(HttpStatusCode.OK);
        var docForbidden = await anonClient.GetAsync($"/api/v1/public/admissions/applications/{app1Created.ApplicationId}/documents/{uploadedDoc.Id}/download?trackingAccessCode=WRONGCDE");
        docForbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var payAppFeeRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/payments",
            new PublicAdmissionPaymentRequest(app1Created.ApplicationNumber, app1Created.TrackingAccessCode, PaymentPurpose.ApplicationFee, "Card", "TXN-APP-001", null),
            JsonOptions);
        payAppFeeRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5. Admin Verification -> Entrance Scores -> Eligibility -> Merit List -> Counseling -> Seat Allocation -> Waitlist Promotion
        var verifyDocRes = await clientA.PutAsJsonAsync(
            $"/api/v1/admissions/documents/{uploadedDoc.Id}/verify",
            new VerifyAdmissionDocumentRequest(null, AdmissionDocumentStatus.Verified, "All marks verified"),
            JsonOptions);
        verifyDocRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync($"/api/v1/admissions/entrance-exams/{exam.Id}/scores",
            new RecordEntranceExamScoreRequest(null, app1Created.ApplicationId, "HT-001", 90m, true, null), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await clientA.PostAsJsonAsync($"/api/v1/admissions/entrance-exams/{exam.Id}/scores",
            new RecordEntranceExamScoreRequest(null, app2Created.ApplicationId, "HT-002", 75m, true, null), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await clientA.PostAsJsonAsync($"/api/v1/admissions/applications/{app1Created.ApplicationId}/evaluate-eligibility",
            new EvaluateEligibilityRequest(null, null, null), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await clientA.PostAsJsonAsync($"/api/v1/admissions/applications/{app2Created.ApplicationId}/evaluate-eligibility",
            new EvaluateEligibilityRequest(null, null, null), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var meritRes = await clientA.PostAsJsonAsync(
            "/api/v1/admissions/merit-list/generate",
            new GenerateMeritListRequest(null, cycle.Id, course.Id, 60m, 40m),
            JsonOptions);
        meritRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var meritList = (await meritRes.Content.ReadFromJsonAsync<List<MeritListEntryDto>>(JsonOptions))!;
        meritList.Count.ShouldBe(2);
        meritList[0].ApplicationNumber.ShouldBe(app1Created.ApplicationNumber);
        meritList[0].Rank.ShouldBe(1);
        meritList[1].Rank.ShouldBe(2);

        var apptRes = await clientA.PostAsJsonAsync(
            $"/api/v1/admissions/counseling-sessions/{session.Id}/appointments",
            new ScheduleCounselingAppointmentRequest(null, app1Created.ApplicationId, "Priority slot"),
            JsonOptions);
        apptRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Seat Allocation: 1 General seat -> App1 Allocated, App2 Waitlisted (#1)
        var allocRes = await clientA.PostAsJsonAsync(
            "/api/v1/admissions/seat-allocations/run",
            new RunSeatAllocationRequest(null, cycle.Id, course.Id, 7),
            JsonOptions);
        allocRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var allocSummary = (await allocRes.Content.ReadFromJsonAsync<SeatAllocationRunSummaryDto>(JsonOptions))!;
        allocSummary.AllocatedCount.ShouldBe(1);
        allocSummary.WaitlistedCount.ShouldBe(1);
        var waitlistedSeat = allocSummary.Allocations.First(x => x.Status == SeatAllocationStatus.Waitlisted);
        waitlistedSeat.WaitlistPosition.ShouldBe(1);

        var promoteRes = await clientA.PostAsJsonAsync(
            $"/api/v1/admissions/seat-allocations/{waitlistedSeat.Id}/promote",
            new PromoteWaitlistedRequest(null, 7, "Additional seat opened"),
            JsonOptions);
        promoteRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var promotedSeat = (await promoteRes.Content.ReadFromJsonAsync<SeatAllocationDto>(JsonOptions))!;
        promotedSeat.Status.ShouldBe(SeatAllocationStatus.Promoted);

        // 6. Approve -> Issue Offer Letter (using template!) -> Public Accept -> Public Pay Admission Fee -> Confirm Enrollment & Student ID
        (await clientA.PostAsJsonAsync($"/api/v1/admissions/applications/{app1Created.ApplicationId}/decide",
            new DecideApplicationRequest(null, true, "Merit Rank #1 approved"), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var offerRes = await clientA.PostAsJsonAsync(
            $"/api/v1/admissions/applications/{app1Created.ApplicationId}/offer-letter",
            new IssueOfferLetterRequest(null, 14, null),
            JsonOptions);
        offerRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var offer = (await offerRes.Content.ReadFromJsonAsync<AdmissionOfferLetterDto>(JsonOptions))!;
        offer.TemplateCode.ShouldBe("ADMISSION-OFFER");
        offer.RenderedBody.ShouldContain("Ada Lovelace");
        offer.RenderedBody.ShouldContain("B.Tech Computer Science");

        var offerAcceptRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/offers/respond",
            new PublicOfferResponseRequest(app1Created.ApplicationNumber, app1Created.TrackingAccessCode, true),
            JsonOptions);
        offerAcceptRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var payAdmFeeRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/payments",
            new PublicAdmissionPaymentRequest(app1Created.ApplicationNumber, app1Created.TrackingAccessCode, PaymentPurpose.AdmissionFee, "BankTransfer", "TXN-ADM-001", null),
            JsonOptions);
        payAdmFeeRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        var enrollRes = await clientA.PostAsJsonAsync(
            $"/api/v1/admissions/applications/{app1Created.ApplicationId}/enroll",
            new ConfirmEnrollmentRequest(null, section.Id, "Confirmed for AI Batch 1"),
            JsonOptions);
        enrollRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var enrolled = (await enrollRes.Content.ReadFromJsonAsync<EnrolledStudentRecordDto>(JsonOptions))!;
        enrolled.StudentIdNumber.ShouldBe("ALP-2026-00001");
        enrolled.SectionName.ShouldBe("AI Batch 1");

        // 6b. Auto-provisioned Student Invitation -> Account Activation -> Linked Student Portal Access
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var studentInvite = await db.UserInvitations.IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.Email == "ada@applicant.edu" && i.TenantId == collegeA.Id);
            studentInvite.ShouldNotBeNull();
            studentInvite.AcceptedAtUtc.ShouldBeNull();
        }

        using var adaClient = await ActivateAndLoginTenantUserAsync("ada@applicant.edu", "AdaStudent!2026");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var adaUser = await db.Users.IgnoreQueryFilters().FirstAsync(u => u.Email == "ada@applicant.edu");
            var adaStudent = await db.Students.IgnoreQueryFilters()
                .FirstAsync(s => s.TenantId == collegeA.Id && s.StudentIdNumber == "ALP-2026-00001");
            adaStudent.UserId.ShouldBe(adaUser.Id);
        }

        var studentPortalRes = await adaClient.GetAsync("/api/v1/student-portal/dashboard");
        studentPortalRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var studentPortal = (await studentPortalRes.Content.ReadFromJsonAsync<StudentPortalDashboardDto>(JsonOptions))!;
        studentPortal.HasLinkedStudentProfile.ShouldBeTrue();
        studentPortal.Overview.ShouldNotBeNull();
        studentPortal.Overview.StudentIdNumber.ShouldBe("ALP-2026-00001");
        studentPortal.Overview.CourseName.ShouldBe("B.Tech Computer Science");

        // 7. Public Tracker returns final Enrolled state + Student ID + timeline
        var trackRes = await anonClient.PostAsJsonAsync(
            "/api/v1/public/admissions/track",
            new TrackPublicApplicationRequest(app1Created.ApplicationNumber, app1Created.TrackingAccessCode),
            JsonOptions);
        trackRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tracked = (await trackRes.Content.ReadFromJsonAsync<AdmissionApplicationDetailDto>(JsonOptions))!;
        tracked.CurrentStage.ShouldBe(AdmissionStage.Enrolled);
        tracked.GeneratedStudentId.ShouldBe("ALP-2026-00001");
        tracked.Timeline.Count.ShouldBeGreaterThanOrEqualTo(6);

        // 8. Admission Report & OpenXML Excel Exports
        var report = await clientA.GetFromJsonAsync<AdmissionReportDto>($"/api/v1/admissions/reports?admissionCycleId={cycle.Id}", JsonOptions);
        report.ShouldNotBeNull();
        report.TotalApplications.ShouldBe(2);
        report.EnrolledCount.ShouldBe(1);
        report.TotalApplicationFeesCollected.ShouldBe(50m);
        report.TotalAdmissionFeesCollected.ShouldBe(500m);

        var reportXlsxRes = await clientA.GetAsync($"/api/v1/admissions/reports/export?admissionCycleId={cycle.Id}");
        reportXlsxRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await using var rStream = await reportXlsxRes.Content.ReadAsStreamAsync();
        using var rZip = new ZipArchive(rStream, ZipArchiveMode.Read);
        using var rReader = new StreamReader(rZip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var reportXml = await rReader.ReadToEndAsync();
        reportXml.ShouldContain("BTCS");

        // 9. Strict Cross-Tenant Isolation (College B cannot access College A admissions)
        var bApps = await clientB.GetFromJsonAsync<PagedResponse<AdmissionApplicationListItemDto>>(
            "/api/v1/admissions/applications?pageNumber=1&pageSize=20",
            JsonOptions);
        bApps!.TotalCount.ShouldBe(0);

        var spoofCycleRead = await clientB.GetAsync($"/api/v1/admissions/cycles?collegeId={collegeA.Id}");
        spoofCycleRead.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var crossAppDetail = await clientB.GetAsync($"/api/v1/admissions/applications/{app1Created.ApplicationId}");
        crossAppDetail.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var crossDocDownload = await clientB.GetAsync($"/api/v1/admissions/documents/{uploadedDoc.Id}/download");
        crossDocDownload.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var spoofReport = await clientB.GetAsync($"/api/v1/admissions/reports?collegeId={collegeA.Id}");
        spoofReport.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 10. Audit trail logged enrollment & email deliveries
        var auditLogs = await clientA.GetFromJsonAsync<PagedResponse<AuditLogDto>>(
            $"/api/v1/colleges/{collegeA.Id}/audit-logs?pageNumber=1&pageSize=50",
            JsonOptions);
        auditLogs!.Items.ShouldContain(a => a.Action == "ADMISSION_ENROLLMENT_CONFIRMED");
        auditLogs.Items.ShouldContain(a => a.Action == "OFFER_LETTER_EMAIL_SENT");
        auditLogs.Items.ShouldContain(a => a.Action == "ENROLLMENT_WELCOME_EMAIL_SENT");
    }

    [Fact]
    public void AdmissionEmailBuilder_OfferAndEnrollmentWelcomeEmails_ShouldIncludeDetailsPortalUrlsAndHtmlEncode()
    {
        var offer = AdmissionEmailBuilder.BuildOfferLetterEmail(
            "Global <Inst>",
            "gitm",
            "admissions@gitm.edu.in",
            "Aarav <Sharma>",
            "GITM-2026-0001",
            "OFR-2026-0001",
            "B.Tech CSE",
            "AI & ML",
            "General",
            1,
            "INR 85000.00 due by 2026-08-01",
            new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero),
            "Provisional Offer OFR-2026-0001",
            "Congratulations on your selection!\nPlease accept before deadline.",
            "http://localhost:4200/");

        offer.Subject.ShouldContain("OFR-2026-0001");
        offer.HtmlBody.ShouldContain("Global &lt;Inst&gt;");
        offer.HtmlBody.ShouldContain("Aarav &lt;Sharma&gt;");
        offer.HtmlBody.ShouldContain("OFR-2026-0001");
        offer.HtmlBody.ShouldContain("http://localhost:4200/admissions/track");
        offer.HtmlBody.ShouldContain("http://localhost:4200/admissions/portal/gitm");
        offer.PlainTextBody.ShouldContain("GITM-2026-0001");

        var welcome = AdmissionEmailBuilder.BuildEnrollmentWelcomeEmail(
            "Global Institute",
            "registrar@gitm.edu.in",
            "Aarav Sharma",
            "GITM-2026-00001",
            "GITM-2026-0001",
            "OFR-2026-0001",
            "AY 2026-27",
            "B.Tech CSE",
            "AI & ML",
            "Section A",
            "General",
            new DateOnly(2026, 7, 15),
            "RCP-20260715-001",
            "INR 85000.00",
            "aarav@example.in",
            "http://localhost:4200",
            "http://localhost:4200/auth/accept-invitation?token=abc123",
            72);

        welcome.Subject.ShouldContain("GITM-2026-00001");
        welcome.HtmlBody.ShouldContain("GITM-2026-00001");
        welcome.HtmlBody.ShouldContain("OFR-2026-0001");
        welcome.HtmlBody.ShouldContain("http://localhost:4200/students/portal");
        welcome.HtmlBody.ShouldContain("http://localhost:4200/auth/login");
        welcome.HtmlBody.ShouldContain("http://localhost:4200/auth/accept-invitation?token=abc123");
        welcome.HtmlBody.ShouldContain("aarav@example.in");
        welcome.PlainTextBody.ShouldContain("Activate Student Account");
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
