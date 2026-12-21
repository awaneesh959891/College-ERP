using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Exams;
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

public sealed class ExaminationEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public ExaminationEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndExaminations_ImmutabilityVersionsRevaluationBacklogsAndAnalytics_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("ex9.super@collegeerp.edu", "PhaseNine", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "EX9A", "ex9-alpha", "Exam Alpha University", "EAU",
                "Alpha Owner", "owner.ex9a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.ex9a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "EX9B", "ex9-beta", "Exam Beta Institute", "EBI",
                "Beta Owner", "owner.ex9b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.ex9b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var clientA = await ActivateAndLoginTenantUserAsync("owner.ex9a@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.ex9b@beta.edu", "BetaStrong!2026");

        // 1. Setup Campus, Building, Classrooms, Academic Structure, Faculty & Students
        var campusA = collegeA.Campuses.First();
        var building = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "EXB-1", "Exam Center Block", 3, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var hall1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "EH-101", "Exam Hall 101", 1, ClassroomType.LectureHall, 60, false, false, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var hall2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "EH-102", "Exam Hall 102", 1, ClassroomType.LectureHall, 60, false, false, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var ay = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Knuth", null, null, null),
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
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSSW", "Systems Engineering", "SW", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var subjTheory = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS401", "Compiler Design", SubjectType.Theory, 4m, 100, 40, 4, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var subjPrac = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS402P", "Compiler Lab", SubjectType.Practical, 2m, 50, 20, 2, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Knuth", hall1.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var invigilator = (await (await clientA.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Donald", null, "Knuth", "donald@alpha.edu", "555-5001",
                new DateOnly(1970, 1, 10), "Male", "1 TeX Way", "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, FacultyDesignation.Professor, EmploymentType.FullTime,
                "Compilers", new DateOnly(2026, 7, 1), null, 18m, "CS-201", null, true),
            JsonOptions)).Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;

        var stu1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-201", "Nora", null, "Lin", "nora.lin@alpha.edu", "555-9201",
                new DateOnly(2006, 5, 10), StudentGender.Female, "A+", "Domestic", "General",
                "15 Scholars Way", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        var stu2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-202", "Omar", null, "Farooq", "omar.farooq@alpha.edu", "555-9202",
                new DateOnly(2006, 7, 19), StudentGender.Male, "B+", "Domestic", "General",
                "16 Scholars Way", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // Link Student 1 account for portal / transcript / revaluation access
        Guid studentRoleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var normStudent = SystemRoles.Student.ToUpperInvariant();
            studentRoleId = await db.Roles.Where(r => r.TenantId == null && r.NormalizedName == normStudent).Select(r => r.Id).FirstAsync();
        }
        (await clientA.PostAsJsonAsync("/api/v1/users/invitations", new InviteUserRequest("nora.lin@alpha.edu", "Nora", "Lin", studentRoleId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
        var studentClient = await ActivateAndLoginTenantUserAsync("nora.lin@alpha.edu", "NoraStrong!2026");

        Guid stu1UserId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            stu1UserId = await db.Users.IgnoreQueryFilters().Where(u => u.Email == "nora.lin@alpha.edu").Select(u => u.Id).FirstAsync();
        }
        (await clientA.PutAsJsonAsync($"/api/v1/students/{stu1.Id}/link-user", new LinkStudentUserRequest(null, stu1UserId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Register course & semester for both students
        foreach (var stId in new[] { stu1.Id, stu2.Id })
        {
            (await clientA.PostAsJsonAsync($"/api/v1/students/{stId}/semester-registrations", new CreateSemesterRegistrationRequest(null, ay.Id, sem.Id, section.Id, 1, "Term 1"), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
            (await clientA.PostAsJsonAsync($"/api/v1/students/{stId}/course-registrations", new CreateCourseRegistrationRequest(null, ay.Id, sem.Id, subjTheory.Id, section.Id, false), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
            (await clientA.PostAsJsonAsync($"/api/v1/students/{stId}/course-registrations", new CreateCourseRegistrationRequest(null, ay.Id, sem.Id, subjPrac.Id, section.Id, false), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        // 2. Grading System + Exam Types (EndSemester & Supplementary)
        var grading = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/grading-systems",
            new UpsertGradingSystemRequest(null, null, "CBCS10", "10-Point CBCS", 10m, 40m, 4m, true, "Standard",
            [
                new UpsertGradingBandInput("O", 90m, 100m, 10m, true, "Outstanding", 1),
                new UpsertGradingBandInput("A+", 80m, 89.99m, 9m, true, "Excellent", 2),
                new UpsertGradingBandInput("A", 70m, 79.99m, 8m, true, "Very Good", 3),
                new UpsertGradingBandInput("B", 50m, 69.99m, 6m, true, "Good", 4),
                new UpsertGradingBandInput("P", 40m, 49.99m, 4m, true, "Pass", 5),
                new UpsertGradingBandInput("F", 0m, 39.99m, 0m, false, "Fail", 6)
            ]),
            JsonOptions)).Content.ReadFromJsonAsync<GradingSystemDto>(JsonOptions))!;

        var endSemType = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/types",
            new UpsertExamTypeRequest(null, "ENDSEM", "End Semester", ExamCategory.EndSemester, 100m, 30m, 70m, 0m, 40m, true, true),
            JsonOptions)).Content.ReadFromJsonAsync<ExamTypeConfigDto>(JsonOptions))!;

        var suppType = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/types",
            new UpsertExamTypeRequest(null, "SUPP", "Supplementary Exam", ExamCategory.Supplementary, 100m, 30m, 70m, 0m, 40m, true, true),
            JsonOptions)).Content.ReadFromJsonAsync<ExamTypeConfigDto>(JsonOptions))!;

        // 3. Question Bank + Question Paper Lifecycle (Draft -> Moderate -> Approve -> Lock)
        var qbItem = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/question-bank",
            new CreateQuestionBankItemRequest(null, subjTheory.Id, "LR Parsing", "Construct an SLR(1) parsing table for expression grammar.", QuestionType.LongAnswer, QuestionDifficulty.Hard, 15m, "Analyze", null, invigilator.Id),
            JsonOptions)).Content.ReadFromJsonAsync<QuestionBankItemDto>(JsonOptions))!;

        var paper = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/question-papers",
            new CreateQuestionPaperRequest(null, null, subjTheory.Id, "QP-CS401-A", "Compiler Design EndSem", "Set A", 70m, 180, "Attempt 5 questions", [new QuestionPaperItemInput(qbItem.Id, "Section A", 15m, true)]),
            JsonOptions)).Content.ReadFromJsonAsync<QuestionPaperDto>(JsonOptions))!;

        (await clientA.PostAsync($"/api/v1/exams/question-papers/{paper.Id}/moderate", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await clientA.PostAsync($"/api/v1/exams/question-papers/{paper.Id}/approve", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var lockedPaper = (await (await clientA.PostAsync($"/api/v1/exams/question-papers/{paper.Id}/lock", null)).Content.ReadFromJsonAsync<QuestionPaperDto>(JsonOptions))!;
        lockedPaper.Status.ShouldBe(QuestionPaperStatus.Locked);

        // 4. Exam Cycle, Timetable Slots (Theory + Practical), Hall & Invigilator Conflicts (409), Seating & Hall Tickets
        var cycleRes = await clientA.PostAsJsonAsync(
            "/api/v1/exams/cycles",
            new CreateExamCycleRequest(null, null, "Fall 2026 End-Semester", ay.Id, sem.Id, course.Id, branch.Id, endSemType.Id, grading.Id, new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 18), 75m, new DateOnly(2026, 12, 31), "Official Fall Exams"),
            JsonOptions);
        cycleRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var cycle = (await cycleRes.Content.ReadFromJsonAsync<ExamCycleDetailDto>(JsonOptions))!;

        // Cross-tenant isolation check: Tenant B must receive 404
        (await clientB.GetAsync($"/api/v1/exams/cycles/{cycle.Cycle.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var theorySlot = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/slots",
            new CreateExamSlotRequest(null, subjTheory.Id, false, new DateOnly(2026, 12, 8), new TimeOnly(9, 30), new TimeOnly(12, 30), 30m, 70m, 0m, 40m, lockedPaper.Id, "No calculators"),
            JsonOptions)).Content.ReadFromJsonAsync<ExamScheduleSlotDto>(JsonOptions))!;

        var pracSlot = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/slots",
            new CreateExamSlotRequest(null, subjPrac.Id, true, new DateOnly(2026, 12, 8), new TimeOnly(10, 0), new TimeOnly(12, 0), 10m, 0m, 40m, 20m, null, "Viva + Implementation"),
            JsonOptions)).Content.ReadFromJsonAsync<ExamScheduleSlotDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/halls",
            new AllocateExamHallRequest(null, theorySlot.Id, hall1.Id, 40, invigilator.Id, null, "Main hall"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Overlapping classroom conflict on same date/time -> 409 Conflict
        (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/halls",
            new AllocateExamHallRequest(null, pracSlot.Id, hall1.Id, 40, null, null, "Double booked room"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Overlapping invigilator conflict in hall2 -> 409 Conflict
        (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/halls",
            new AllocateExamHallRequest(null, pracSlot.Id, hall2.Id, 40, invigilator.Id, null, "Double booked invigilator"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var seats = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/seating",
            new AutoGenerateSeatingRequest(null, theorySlot.Id, 6),
            JsonOptions)).Content.ReadFromJsonAsync<List<ExamSeatAssignmentDto>>(JsonOptions))!;
        seats.Count.ShouldBe(2);

        var tickets = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/hall-tickets",
            new GenerateHallTicketsRequest(null, true),
            JsonOptions)).Content.ReadFromJsonAsync<List<ExamHallTicketDto>>(JsonOptions))!;
        tickets.Count.ShouldBe(2);
        tickets.All(t => t.IsEligible).ShouldBeTrue();
        tickets[0].VerificationReference.ShouldStartWith("VER-");
        tickets[0].DocumentVersion.ShouldBe(1);
        tickets[0].AcademicYearName.ShouldNotBeNullOrWhiteSpace();
        tickets[0].ExamTypeName.ShouldNotBeNullOrWhiteSpace();

        // Public QR verification endpoint + Revoke + Reissue (v2)
        using var publicClient = _factory.CreateClient();
        var verifyOk = await publicClient.GetFromJsonAsync<PublicHallTicketVerificationDto>(
            $"/api/v1/exams/hall-tickets/verify/{tickets[0].TicketNumber}",
            JsonOptions);
        verifyOk.ShouldNotBeNull();
        verifyOk.Found.ShouldBeTrue();
        verifyOk.IsValid.ShouldBeTrue();
        verifyOk.DocumentVersion.ShouldBe(1);

        var revokeRes = await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/hall-tickets/{tickets[0].Id}/revoke",
            new RevokeHallTicketRequest(null, "Temporary fee hold check"),
            JsonOptions);
        revokeRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var revokedTicket = (await revokeRes.Content.ReadFromJsonAsync<ExamHallTicketDto>(JsonOptions))!;
        revokedTicket.IsRevoked.ShouldBeTrue();

        var verifyRevoked = await publicClient.GetFromJsonAsync<PublicHallTicketVerificationDto>(
            $"/api/v1/exams/hall-tickets/verify/{tickets[0].TicketNumber}",
            JsonOptions);
        verifyRevoked!.IsValid.ShouldBeFalse();
        verifyRevoked.IsRevoked.ShouldBeTrue();

        var reissueRes = await clientA.PostAsJsonAsync(
            $"/api/v1/exams/cycles/{cycle.Cycle.Id}/hall-tickets/{tickets[0].Id}/reissue",
            new ReissueHallTicketRequest(null, true, "Cleared by controller"),
            JsonOptions);
        reissueRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var reissuedTicket = (await reissueRes.Content.ReadFromJsonAsync<ExamHallTicketDto>(JsonOptions))!;
        reissuedTicket.IsRevoked.ShouldBeFalse();
        reissuedTicket.IsEligible.ShouldBeTrue();
        reissuedTicket.DocumentVersion.ShouldBe(2);

        // Role isolation check: Student blocked with 403 from cycle management
        (await studentClient.PostAsJsonAsync(
            "/api/v1/exams/types",
            new UpsertExamTypeRequest(null, "HACK", "Unauthorized", ExamCategory.MidTerm, 50m, 20m, 30m, 0m, 40m, false, false),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // 5. Marks Entry -> Verify -> Approve -> Publish -> GPA/CGPA + Backlogs + Immutability Check (409)
        // Theory: stu1 scores 15+20=35 (FAIL), stu2 scores 28+60=88 (A+, PASS)
        (await clientA.PostAsJsonAsync(
            "/api/v1/exam-results/marks",
            new BatchEnterExamMarksRequest(null, theorySlot.Id, true,
            [
                new StudentMarkEntryCommand(stu1.Id, 15m, 0m, 20m, 0m, false, null),
                new StudentMarkEntryCommand(stu2.Id, 28m, 0m, 60m, 0m, false, null)
            ]),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Practical: both pass (stu1=45/50=90% O, stu2=40/50=80% A+)
        (await clientA.PostAsJsonAsync(
            "/api/v1/exam-results/marks",
            new BatchEnterExamMarksRequest(null, pracSlot.Id, true,
            [
                new StudentMarkEntryCommand(stu1.Id, 10m, 35m, 0m, 0m, false, null),
                new StudentMarkEntryCommand(stu2.Id, 8m, 32m, 0m, 0m, false, null)
            ]),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Verify & Approve both slots
        foreach (var slId in new[] { theorySlot.Id, pracSlot.Id })
        {
            (await clientA.PostAsJsonAsync("/api/v1/exam-results/marks/verify", new VerifyOrApproveMarksRequest(null, slId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await clientA.PostAsJsonAsync("/api/v1/exam-results/marks/approve", new VerifyOrApproveMarksRequest(null, slId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        // Publish Result v1
        var v1 = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exam-results/cycles/{cycle.Cycle.Id}/publish",
            new PublishExamResultsRequest(null, "Initial Fall 2026 Result Publication"),
            JsonOptions)).Content.ReadFromJsonAsync<ExamResultVersionDto>(JsonOptions))!;
        v1.VersionNumber.ShouldBe(1);
        v1.PassCount.ShouldBe(1);
        v1.FailCount.ShouldBe(1);

        // IMMUTABILITY CHECK: attempting silent edit on published marks MUST return 409 Conflict & log SILENT_EDIT_BLOCKED
        var silentEditRes = await clientA.PostAsJsonAsync(
            "/api/v1/exam-results/marks",
            new BatchEnterExamMarksRequest(null, theorySlot.Id, true, [new StudentMarkEntryCommand(stu1.Id, 28m, 0m, 60m, 0m, false, "Silent bypass")]),
            JsonOptions);
        silentEditRes.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var auditLogsAfterBlock = await clientA.GetFromJsonAsync<List<ExamResultAuditLogDto>>($"/api/v1/exam-results/cycles/{cycle.Cycle.Id}/audit-logs", JsonOptions);
        auditLogsAfterBlock!.Any(l => l.ActionType == "SILENT_EDIT_BLOCKED").ShouldBeTrue();

        // 6. Verify Backlog Created for stu1 (Compiler Design), then Authorized Revaluation Review -> Revised to 82 (A+) -> Clears Backlog & Bumps Result Version v2!
        var backlogsBefore = await clientA.GetFromJsonAsync<List<StudentBacklogDto>>($"/api/v1/exam-results/backlogs?studentId={stu1.Id}", JsonOptions);
        backlogsBefore!.Count.ShouldBe(1);
        backlogsBefore[0].Status.ShouldBe(BacklogStatus.Open);

        var gridAfterPub = await clientA.GetFromJsonAsync<List<MarksGridRowDto>>($"/api/v1/exam-results/slots/{theorySlot.Id}/marks", JsonOptions);
        var stu1TheoryMarkId = gridAfterPub!.First(r => r.StudentId == stu1.Id).MarkId!.Value;

        var revReq = (await (await studentClient.PostAsJsonAsync(
            "/api/v1/exam-results/revaluations",
            new SubmitRevaluationRequest(null, stu1TheoryMarkId, "Part B page 4 unchecked"),
            JsonOptions)).Content.ReadFromJsonAsync<RevaluationRequestDto>(JsonOptions))!;

        var revReviewed = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/exam-results/revaluations/{revReq.Id}/review",
            new ReviewRevaluationRequest(null, RevaluationStatus.MarksRevised, 26m, 0m, 56m, 0m, "Question 4 graded (+47 marks)"),
            JsonOptions)).Content.ReadFromJsonAsync<RevaluationRequestDto>(JsonOptions))!;
        revReviewed.Status.ShouldBe(RevaluationStatus.MarksRevised);
        revReviewed.RevisedTotalMarks.ShouldBe(82m);

        var versions = await clientA.GetFromJsonAsync<List<ExamResultVersionDto>>($"/api/v1/exam-results/cycles/{cycle.Cycle.Id}/versions", JsonOptions);
        versions!.Count.ShouldBe(2);
        versions.Any(v => v.VersionNumber == 2).ShouldBeTrue();

        // Student 1 Transcript now shows Result v2 Pass & Backlog Cleared!
        var transcript = await studentClient.GetFromJsonAsync<StudentTranscriptDto>("/api/v1/exam-results/transcript", JsonOptions);
        transcript!.CumulativeGpa.ShouldBeGreaterThan(8m);
        transcript.ActiveBacklogsCount.ShouldBe(0);
        transcript.GradeCards[0].Header.ResultVersionNumber.ShouldBe(2);

        // 7. Supplementary Cycle Registration & Analytics + Excel Export
        var suppCycle = (await (await clientA.PostAsJsonAsync(
            "/api/v1/exams/cycles",
            new CreateExamCycleRequest(null, null, "Spring 2027 Supplementary", ay.Id, sem.Id, course.Id, branch.Id, suppType.Id, grading.Id, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 20), 0m, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<ExamCycleDetailDto>(JsonOptions))!;
        suppCycle.Cycle.ExamCategory.ShouldBe(ExamCategory.Supplementary);

        var analytics = await clientA.GetFromJsonAsync<ExamAnalyticsDto>("/api/v1/exam-results/analytics", JsonOptions);
        analytics!.OverallPassPercentage.ShouldBe(100m);
        analytics.BySubject.Count.ShouldBe(2);

        var exportRes = await clientA.GetAsync("/api/v1/exam-results/analytics/export");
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
