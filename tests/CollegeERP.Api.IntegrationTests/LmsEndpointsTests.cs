using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Lms;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class LmsEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public LmsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndLms_SequentialAccessPdfStorageAssignmentsQuizGradingForumAndCertificate_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("lms11.super@collegeerp.edu", "PhaseEleven", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "LMSA", "lms-alpha", "LMS Alpha University", "LAU",
                "Alpha Owner", "owner.lms11a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.lms11a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "LMSB", "lms-beta", "LMS Beta Institute", "LBI",
                "Beta Owner", "owner.lms11b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.lms11b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var staffClient = await ActivateAndLoginTenantUserAsync("owner.lms11a@alpha.edu", "AlphaStrong!2026");
        var betaClient = await ActivateAndLoginTenantUserAsync("owner.lms11b@beta.edu", "BetaStrong!2026");

        // Setup Campus, Academic Structure, Faculty, and Student Account (with Student role for self-learning flow)
        var campusA = collegeA.Campuses.First();
        var building = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "LB-1", "Learning Block", 2, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var room = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "LR-101", "Room 101", 1, ClassroomType.LectureHall, 60, false, false, true),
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
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Dijkstra", null, null, null),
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
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSALG", "Algorithms", "AL", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var subject = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS501", "Graph Algorithms", SubjectType.Theory, 4m, 100, 40, 4, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var section = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Dijkstra", room.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var instructor = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Edsger", null, "Dijkstra", "edsger@alpha.edu", "555-6001",
                new DateOnly(1968, 5, 11), "Male", "1 Shortest Path", "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, FacultyDesignation.Professor, EmploymentType.FullTime,
                "Graph Theory", new DateOnly(2026, 7, 1), null, 18m, "CS-101", null, true),
            JsonOptions)).Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;

        var studentEmail = "alan.turing@alpha.edu";
        var student = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "LMS-101", "Alan", null, "Turing", studentEmail, "555-8801",
                new DateOnly(2006, 6, 23), StudentGender.Male, "A+", "Domestic", "General",
                "10 Computation Rd", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // Create and login Student user with Student role (lms.learn permission only!)
        var studentClient = await InviteAcceptAndLoginStudentAsync(staffClient, studentEmail, "StudentStrong!2026");

        // 1. Create & Publish LMS Course with Sequential Access Policy
        var lmsCourse = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/lms/courses",
            new UpsertLmsCourseRequest(
                null, null, "CS501-LMS", "Graph Algorithms Studio", "Interactive LMS Edition",
                "Complete sequential study of BFS, DFS, Dijkstra, and MST.",
                ay.Id, sem.Id, course.Id, subject.Id, instructor.Id, null,
                ContentAccessPolicy.SequentialModules, RequireSequentialProgress: true,
                MinimumCompletionPercentForCertificate: 80m, MinimumPassScorePercent: 50m, CertificateEnabled: true, CoverColorTheme: "indigo"),
            JsonOptions)).Content.ReadFromJsonAsync<LmsCourseDetailDto>(JsonOptions))!;

        // Tenant Isolation check
        (await betaClient.GetAsync($"/api/v1/lms/courses/{lmsCourse.Course.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Modules & Lessons (Video + PDF with real storage upload)
        var mod1 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/modules",
            new UpsertLmsModuleRequest(null, null, "Module 1: Graph Traversal", "BFS and DFS", 1, true, null),
            JsonOptions)).Content.ReadFromJsonAsync<LmsLearningModuleDto>(JsonOptions))!;

        var mod2 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/modules",
            new UpsertLmsModuleRequest(null, null, "Module 2: Shortest Paths", "Dijkstra Algorithm", 2, true, null),
            JsonOptions)).Content.ReadFromJsonAsync<LmsLearningModuleDto>(JsonOptions))!;

        var lesson1 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/modules/{mod1.Id}/lessons",
            new UpsertLmsLessonRequest(null, null, "BFS Video Lecture", LessonContentType.Mixed, "Traversal", "https://cdn.collegeerp.local/bfs.mp4", "# Breadth First Search\nQueue-based traversal.", null, 25, 1, true, false),
            JsonOptions)).Content.ReadFromJsonAsync<LmsLessonDto>(JsonOptions))!;

        var lesson2 = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/modules/{mod2.Id}/lessons",
            new UpsertLmsLessonRequest(null, null, "Dijkstra Slides", LessonContentType.PdfMaterial, "Shortest path notes", null, "# Dijkstra\nGreedy relaxation.", null, 30, 1, true, false),
            JsonOptions)).Content.ReadFromJsonAsync<LmsLessonDto>(JsonOptions))!;

        // Upload real PDF bytes to Lesson 1
        using var pdfContent = new MultipartFormDataContent();
        var pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4\n1 0 obj <<>> endobj\ntrailer <<>>\n%%EOF");
        var fileContent = new ByteArrayContent(pdfBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        pdfContent.Add(fileContent, "file", "bfs-notes.pdf");

        var uploadRes = await staffClient.PostAsync($"/api/v1/lms/lessons/{lesson1.Id}/attachment", pdfContent);
        uploadRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lesson1Updated = (await uploadRes.Content.ReadFromJsonAsync<LmsLessonDto>(JsonOptions))!;
        lesson1Updated.AttachmentFileName.ShouldBe("bfs-notes.pdf");

        // Publish Course
        (await staffClient.PostAsync($"/api/v1/lms/courses/{lmsCourse.Course.Id}/publish", null)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Non-enrolled student is blocked from sequential/enrolled course access (403)
        var unEnrolledProgress = await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/lessons/{lesson1.Id}/progress",
            new RecordLessonProgressRequest(null, null, 60, 100, true));
        unEnrolledProgress.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Enroll student self
        var enrollRes = await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/enroll",
            new EnrollLmsStudentRequest(null, null));
        enrollRes.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Download PDF material as enrolled learner
        var downloadPdfRes = await studentClient.GetAsync($"/api/v1/lms/lessons/{lesson1.Id}/attachment");
        downloadPdfRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloadPdfRes.Content.ReadAsByteArrayAsync()).Length.ShouldBe(pdfBytes.Length);

        // Sequential enforcement: Module 2 / Lesson 2 must be blocked (403) before Lesson 1 is completed!
        var lockedRes = await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/lessons/{lesson2.Id}/progress",
            new RecordLessonProgressRequest(null, null, 10, 100, true));
        lockedRes.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Complete Lesson 1 -> Unlocks Lesson 2 -> Complete Lesson 2 -> 100% completion
        var p1 = await (await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/lessons/{lesson1.Id}/progress",
            new RecordLessonProgressRequest(null, null, 1500, 100, true))).Content.ReadFromJsonAsync<LmsLessonProgressResultDto>(JsonOptions);
        p1!.CourseCompletionPercent.ShouldBe(50m);

        var p2 = await (await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/lessons/{lesson2.Id}/progress",
            new RecordLessonProgressRequest(null, null, 1800, 100, true))).Content.ReadFromJsonAsync<LmsLessonProgressResultDto>(JsonOptions);
        p2!.CourseCompletionPercent.ShouldBe(100m);

        // 2. Assignment Submission & Grading
        var assignment = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/assignments",
            new UpsertLmsAssignmentRequest(null, null, mod1.Id, "Implement BFS", "Implement BFS in C#.", DateTimeOffset.UtcNow.AddDays(5), 100m, true, 10m, LmsAssignmentStatus.Published),
            JsonOptions)).Content.ReadFromJsonAsync<LmsAssignmentDto>(JsonOptions))!;

        var subRes = await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/assignments/{assignment.Id}/submit",
            new SubmitLmsAssignmentRequest(null, null, "Queue-based BFS implemented with O(V+E) complexity."));
        subRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = (await subRes.Content.ReadFromJsonAsync<LmsAssignmentSubmissionDto>(JsonOptions))!;

        var gradedSub = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/submissions/{submission.Id}/grade",
            new GradeLmsSubmissionRequest(null, 94m, "Clean queue handling", false),
            JsonOptions)).Content.ReadFromJsonAsync<LmsAssignmentSubmissionDto>(JsonOptions))!;
        gradedSub.FinalScore.ShouldBe(94m);

        // 3. Question Bank, Timed Quiz Start (Withholding Answers), and Auto-Grading
        var qb1 = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/lms/question-bank",
            new CreateLmsQuestionBankItemRequest(
                null, subject.Id, lmsCourse.Course.Id, "BFS",
                "Which data structure drives Breadth-First Search?",
                LmsQuestionKind.SingleChoice,
                [new QuizOptionDto("A", "Queue"), new QuizOptionDto("B", "Priority Stack")],
                ["A"],
                "BFS visits vertices level by level using a FIFO queue.",
                10m, "Easy"),
            JsonOptions)).Content.ReadFromJsonAsync<LmsQuestionBankItemDto>(JsonOptions))!;

        var quiz = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/quizzes",
            new UpsertLmsQuizRequest(
                null, null, mod1.Id, "Module 1 Quiz", LmsAssessmentKind.GradedQuiz, "Answer all questions",
                15, 60m, 2, false, true, true, null, null,
                [new UpsertLmsQuizQuestionInput(qb1.Id, 10m, 1)]),
            JsonOptions)).Content.ReadFromJsonAsync<LmsQuizDto>(JsonOptions))!;

        var startAttempt = (await (await studentClient.PostAsync($"/api/v1/lms/quizzes/{quiz.Id}/attempts/start", null))
            .Content.ReadFromJsonAsync<StartQuizAttemptResponseDto>(JsonOptions))!;
        startAttempt.Questions.Count.ShouldBe(1);

        var submitAttempt = (await (await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/quiz-attempts/{startAttempt.AttemptId}/submit",
            new SubmitQuizAttemptRequest(null, [new StudentQuizAnswerInput(qb1.Id, ["A"], null)]),
            JsonOptions)).Content.ReadFromJsonAsync<LmsQuizAttemptDto>(JsonOptions))!;
        submitAttempt.Passed.ShouldBeTrue();
        submitAttempt.Percentage.ShouldBe(100m);

        // 4. Announcements, Discussion Forum (+ Endorsement), Faculty Feedback, Certificate & Analytics
        (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/announcements",
            new CreateLmsAnnouncementRequest(null, "Office Hours", "Fridays at 4 PM", true)))
            .StatusCode.ShouldBe(HttpStatusCode.Created);

        var thread = (await (await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/discussions",
            new CreateDiscussionThreadRequest(null, mod1.Id, "BFS Edge Cases", "How to handle disconnected components?", false),
            JsonOptions)).Content.ReadFromJsonAsync<LmsDiscussionThreadDto>(JsonOptions))!;

        var reply = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/discussions/{thread.Id}/replies",
            new CreateDiscussionReplyRequest(null, "Loop over all unvisited vertices as roots."),
            JsonOptions)).Content.ReadFromJsonAsync<LmsDiscussionReplyDto>(JsonOptions))!;

        var endorsed = (await (await staffClient.PostAsync($"/api/v1/lms/discussions/replies/{reply.Id}/endorse?endorsed=true", null))
            .Content.ReadFromJsonAsync<LmsDiscussionReplyDto>(JsonOptions))!;
        endorsed.IsInstructorEndorsed.ShouldBeTrue();

        (await staffClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/feedback",
            new CreateLmsFacultyFeedbackRequest(null, student.Id, "Algorithm Clarity", 5, "Excellent BFS implementation.")))
            .StatusCode.ShouldBe(HttpStatusCode.Created);

        var cert = (await (await studentClient.PostAsJsonAsync(
            $"/api/v1/lms/courses/{lmsCourse.Course.Id}/certificates/issue",
            new EnrollLmsStudentRequest(null, null),
            JsonOptions)).Content.ReadFromJsonAsync<LmsCompletionCertificateDto>(JsonOptions))!;
        cert.CompletionPercent.ShouldBe(100m);
        cert.VerificationHash.ShouldNotBeNullOrWhiteSpace();

        var verifiedCert = await staffClient.GetFromJsonAsync<LmsCompletionCertificateDto>($"/api/v1/lms/certificates/{cert.CertificateNumber}/verify", JsonOptions);
        verifiedCert!.Id.ShouldBe(cert.Id);

        var analytics = await staffClient.GetFromJsonAsync<LmsAnalyticsDto>("/api/v1/lms/analytics", JsonOptions);
        analytics!.TotalCourses.ShouldBe(1);
        analytics.CertificatesIssuedCount.ShouldBe(1);
        analytics.QuizPassRatePercent.ShouldBe(100m);

        var exportRes = await staffClient.GetAsync("/api/v1/lms/analytics/export");
        exportRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        exportRes.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    private async Task<HttpClient> InviteAcceptAndLoginStudentAsync(HttpClient staffClient, string email, string password)
    {
        var roles = await staffClient.GetFromJsonAsync<PagedResponse<RoleDto>>("/api/v1/roles?pageNumber=1&pageSize=50", JsonOptions);
        var studentRole = roles!.Items.First(r => r.Name == SystemRoles.Student);

        var invRes = await staffClient.PostAsJsonAsync(
            "/api/v1/users/invitations",
            new InviteUserRequest(email, "Alan", "Turing", studentRole.Id));
        invRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await ActivateAndLoginTenantUserAsync(email, password);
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
