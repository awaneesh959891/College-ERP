using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Timetable;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class TimetableAndAttendanceEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public TimetableAndAttendanceEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndTimetableConflictsPublishing_AndMultiModeAttendanceWorkflows_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("tt8.super@collegeerp.edu", "PhaseEight", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "TT8A", "tt8-alpha", "Timetable Alpha College", "TAC",
                "Alpha Owner", "owner.tt8a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.tt8a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "TT8B", "tt8-beta", "Timetable Beta Institute", "TBI",
                "Beta Owner", "owner.tt8b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.tt8b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var clientA = await ActivateAndLoginTenantUserAsync("owner.tt8a@alpha.edu", "AlphaStrong!2026");
        var clientB = await ActivateAndLoginTenantUserAsync("owner.tt8b@beta.edu", "BetaStrong!2026");

        // 1. Setup College A Campus, Building, Lecture Hall, Computer Lab & Academic Structure
        var campusA = collegeA.Campuses.First();
        var building = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "ENG-1", "Engineering Block 1", 4, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var lectureHall = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "LH-101", "Lecture Hall 101", 1, ClassroomType.LectureHall, 60, true, true, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var compLab = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "LAB-201", "Systems Computer Lab", 2, ClassroomType.ComputerLab, 40, true, false, true),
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
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Dijkstra", null, null, null),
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
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSAI", "AI & Systems", "AI", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var subject = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS301", "Operating Systems", SubjectType.Theory, 4m, 100, 40, 4, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var labSubject = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/subjects",
            new UpsertSubjectRequest(null, dept.Id, branch.Id, 1, "CS302L", "OS Kernel Lab", SubjectType.Lab, 2m, 100, 40, 2, false),
            JsonOptions)).Content.ReadFromJsonAsync<SubjectDto>(JsonOptions))!;

        var section = (await (await clientA.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Dijkstra", lectureHall.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        // 2. Create 2 Faculty + 2 Students (Student 1 has linked account + Guardian for parent notifications)
        var fac1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Edsger", null, "Dijkstra", "edsger@alpha.edu", "555-4001",
                new DateOnly(1975, 5, 11), "Male", "1 Graph Rd", "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, FacultyDesignation.Professor, EmploymentType.FullTime,
                "Operating Systems", new DateOnly(2026, 7, 1), null, 18m, "CS-101", null, true),
            JsonOptions)).Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;

        var fac2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/faculty",
            new CreateFacultyRequest(
                null, null, "Barbara", null, "Liskov", "barbara@alpha.edu", "555-4002",
                new DateOnly(1976, 11, 7), "Female", "2 Abstraction Way", "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, FacultyDesignation.Professor, EmploymentType.FullTime,
                "Distributed Computing", new DateOnly(2026, 7, 1), null, 18m, "CS-102", null, true),
            JsonOptions)).Content.ReadFromJsonAsync<FacultyDetailDto>(JsonOptions))!;

        var stu1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-101", "Aarav", null, "Mehta", "aarav.mehta@alpha.edu", "555-9101",
                new DateOnly(2006, 2, 10), StudentGender.Male, "O+", "Domestic", "General",
                "10 Dorm Lane", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        var stu2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CS-102", "Elena", null, "Rossi", "elena.rossi@alpha.edu", "555-9102",
                new DateOnly(2006, 4, 15), StudentGender.Female, "A+", "Domestic", "General",
                "12 Dorm Lane", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // Add primary guardian to stu1 for parent notifications + link Student user account for QR self check-in
        (await clientA.PostAsJsonAsync(
            $"/api/v1/students/{stu1.Id}/guardians",
            new UpsertStudentGuardianRequest(null, null, "Vikram Mehta", GuardianRelationship.Father, "555-9199", "vikram.mehta@parent.org", "Architect", "Boston", true, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        Guid studentRoleId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var normStudent = SystemRoles.Student.ToUpperInvariant();
            studentRoleId = await db.Roles.Where(r => r.TenantId == null && r.NormalizedName == normStudent).Select(r => r.Id).FirstAsync();
        }

        (await clientA.PostAsJsonAsync("/api/v1/users/invitations", new InviteUserRequest("aarav.mehta@alpha.edu", "Aarav", "Mehta", studentRoleId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
        var studentClient = await ActivateAndLoginTenantUserAsync("aarav.mehta@alpha.edu", "AaravStrong!2026");

        Guid stu1UserId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            stu1UserId = await db.Users.IgnoreQueryFilters().Where(u => u.Email == "aarav.mehta@alpha.edu").Select(u => u.Id).FirstAsync();
        }

        (await clientA.PutAsJsonAsync($"/api/v1/students/{stu1.Id}/link-user", new LinkStudentUserRequest(null, stu1UserId), JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        foreach (var stId in new[] { stu1.Id, stu2.Id })
        {
            (await clientA.PostAsJsonAsync(
                $"/api/v1/students/{stId}/course-registrations",
                new CreateCourseRegistrationRequest(null, ay.Id, sem.Id, subject.Id, section.Id, false),
                JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        // 3. Timetable Creation, Faculty Availability Block, Conflict Detection (409), Publish, Version History & Substitution
        (await clientA.PostAsJsonAsync(
            "/api/v1/timetables/faculty-availability",
            new UpsertFacultyAvailabilityRequest(null, fac1.Id, DayOfWeek.Wednesday, new TimeOnly(14, 0), new TimeOnly(16, 0), false, "Research Council"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var createSchedRes = await clientA.PostAsJsonAsync(
            "/api/v1/timetables",
            new CreateTimetableScheduleRequest(null, null, "CSE Sem 1 Sec A Master", ay.Id, sem.Id, course.Id, branch.Id, section.Id, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), "Initial schedule"),
            JsonOptions);
        createSchedRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var schedule = (await createSchedRes.Content.ReadFromJsonAsync<TimetableScheduleDetailDto>(JsonOptions))!;

        // Cross-tenant isolation check: Tenant B must receive 404
        (await clientB.GetAsync($"/api/v1/timetables/{schedule.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Add Lecture Slot (Mon 09:00-10:00) & Computer Lab Slot (Tue 14:00-16:00)
        var lecEntryRes = await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/entries",
            new UpsertTimetableEntryRequest(null, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), TimetableSlotKind.Lecture, subject.Id, subject.Name, fac1.Id, lectureHall.Id, null, false, null, null),
            JsonOptions);
        lecEntryRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var lecEntry = (await lecEntryRes.Content.ReadFromJsonAsync<TimetableEntryDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/entries",
            new UpsertTimetableEntryRequest(null, DayOfWeek.Tuesday, new TimeOnly(14, 0), new TimeOnly(16, 0), TimetableSlotKind.Lab, labSubject.Id, labSubject.Name, fac2.Id, compLab.Id, null, true, "Batch B1", null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Blocked faculty availability conflict check -> 409 Conflict
        var blockedSlotRes = await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/entries",
            new UpsertTimetableEntryRequest(null, DayOfWeek.Wednesday, new TimeOnly(14, 30), new TimeOnly(15, 30), TimetableSlotKind.Lecture, subject.Id, subject.Name, fac1.Id, lectureHall.Id, null, false, null, null),
            JsonOptions);
        blockedSlotRes.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Overlapping room/faculty/section conflict -> 409 Conflict
        (await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/entries",
            new UpsertTimetableEntryRequest(null, DayOfWeek.Monday, new TimeOnly(9, 30), new TimeOnly(10, 30), TimetableSlotKind.Lecture, subject.Id, "Extra Tutorial", fac1.Id, lectureHall.Id, null, false, null, null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // Room Availability API verifies LH-101 occupied Mon 09:00-10:00 while LAB-201 free
        var roomsAvail = await clientA.GetFromJsonAsync<List<RoomAvailabilityDto>>(
            "/api/v1/timetables/room-availability?dayOfWeek=Monday&startTime=09:00&endTime=10:00", JsonOptions);
        roomsAvail!.First(r => r.ClassroomId == lectureHall.Id).IsAvailableForSlot.ShouldBeFalse();
        roomsAvail!.First(r => r.ClassroomId == compLab.Id).IsAvailableForSlot.ShouldBeTrue();

        // Publish Timetable -> creates Version Snapshot + syncs to Student & Faculty views
        var pubRes = await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/publish",
            new PublishTimetableRequest(null, "Published for Fall Term", true),
            JsonOptions);
        pubRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var publishedSched = (await pubRes.Content.ReadFromJsonAsync<TimetableScheduleDetailDto>(JsonOptions))!;
        publishedSched.Status.ShouldBe(TimetableStatus.Published);
        publishedSched.Versions.Count.ShouldBe(1);
        publishedSched.ChangeLogs.Count.ShouldBeGreaterThanOrEqualTo(3);

        // Assign Substitute Faculty
        (await clientA.PostAsJsonAsync(
            "/api/v1/timetables/substitutions",
            new CreateTimetableSubstitutionRequest(null, schedule.Id, lecEntry.Id, new DateOnly(2026, 9, 14), fac2.Id, compLab.Id, null, "Keynote travel"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Verify Student & Faculty Timetable Views while v1 is Published
        var stuTt = await studentClient.GetFromJsonAsync<ResolvedTimetableViewDto>("/api/v1/timetables/student-view", JsonOptions);
        stuTt!.Entries.Count.ShouldBe(2);
        var facTt = await clientA.GetFromJsonAsync<ResolvedTimetableViewDto>($"/api/v1/timetables/faculty-view?facultyMemberId={fac1.Id}", JsonOptions);
        facTt!.Entries.Count.ShouldBe(1);

        // Create New Draft Version v2
        var newVer = (await (await clientA.PostAsJsonAsync(
            $"/api/v1/timetables/{schedule.Id}/new-version",
            new CreateNewTimetableVersionRequest(null, "Mid-semester room rebalance"),
            JsonOptions)).Content.ReadFromJsonAsync<TimetableScheduleDetailDto>(JsonOptions))!;
        newVer.CurrentVersionNumber.ShouldBe(2);

        // 4. Configurable Attendance Rule + Role Isolation (Student 403 on rule config)
        var forbiddenRule = await studentClient.PostAsJsonAsync(
            "/api/v1/attendance/rules",
            new UpsertAttendanceRuleRequest(null, null, null, "Hack Rule", 10m, 20m, 5m, 30, 1m, 0, false, true, 15, false, false, 7, true),
            JsonOptions);
        forbiddenRule.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/rules",
            new UpsertAttendanceRuleRequest(null, null, null, "CSE Policy", 75m, 80m, 65m, 10, 1.0m, 0, false, true, 15, true, true, 7, true),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5. Manual Attendance + Duplicate Prevention (409) + Parent Absence Notification
        var sessionDate1 = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2));
        var manualRes = await clientA.PostAsJsonAsync(
            "/api/v1/attendance/sessions/manual",
            new CreateManualAttendanceSessionRequest(
                null, lecEntry.Id, ay.Id, sem.Id, course.Id, branch.Id, section.Id, subject.Id, fac1.Id, lectureHall.Id,
                sessionDate1, new TimeOnly(9, 0), new TimeOnly(10, 0), "Process Scheduling",
                [
                    new AttendanceStudentEntryCommand(stu1.Id, StudentSessionAttendanceStatus.Absent, null, "Sick"),
                    new AttendanceStudentEntryCommand(stu2.Id, StudentSessionAttendanceStatus.Present, null, null)
                ]),
            JsonOptions);
        manualRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var sess1 = (await manualRes.Content.ReadFromJsonAsync<AttendanceSessionDetailDto>(JsonOptions))!;
        var stu1Record = sess1.Records.First(r => r.StudentId == stu1.Id);
        stu1Record.ParentNotified.ShouldBeTrue();

        // Verify Parent Notification StudentCommunication was created
        var comms = await clientA.GetFromJsonAsync<List<StudentCommunicationDto>>($"/api/v1/students/{stu1.Id}/communications", JsonOptions);
        comms!.Any(c => c.RecipientAddress == "vikram.mehta@parent.org" && c.Subject.Contains("Absence Alert")).ShouldBeTrue();

        // Duplicate session at same date/start time/subject/section -> 409 Conflict
        (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/sessions/manual",
            new CreateManualAttendanceSessionRequest(
                null, null, ay.Id, sem.Id, course.Id, branch.Id, section.Id, subject.Id, fac1.Id, lectureHall.Id,
                sessionDate1, new TimeOnly(9, 0), new TimeOnly(10, 0), "Duplicate Check",
                [new AttendanceStudentEntryCommand(stu1.Id, StudentSessionAttendanceStatus.Present, null, null)]),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // 6. Bulk Attendance + QR Check-In + Duplicate QR Prevention (409)
        var sessionDateToday = DateOnly.FromDateTime(DateTime.UtcNow);
        var qrStartTime = TimeOnly.FromDateTime(DateTime.UtcNow);
        var qrEndTime = qrStartTime.AddHours(1);
        var manualTodayRes = await clientA.PostAsJsonAsync(
            "/api/v1/attendance/sessions/manual",
            new CreateManualAttendanceSessionRequest(
                null, null, ay.Id, sem.Id, course.Id, branch.Id, section.Id, subject.Id, fac1.Id, lectureHall.Id,
                sessionDateToday, qrStartTime, qrEndTime, "Memory Paging (QR)",
                [new AttendanceStudentEntryCommand(stu2.Id, StudentSessionAttendanceStatus.Present, null, null)]),
            JsonOptions);
        manualTodayRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var sessToday = (await manualTodayRes.Content.ReadFromJsonAsync<AttendanceSessionDetailDto>(JsonOptions))!;

        var qrGenRes = await clientA.PostAsJsonAsync(
            $"/api/v1/attendance/sessions/{sessToday.Session.Id}/qr",
            new GenerateQrCodeRequest(null, 15),
            JsonOptions);
        qrGenRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var qrInfo = (await qrGenRes.Content.ReadFromJsonAsync<QrAttendanceSessionDto>(JsonOptions))!;

        // Linked student checks in via QR
        var checkInRes = await studentClient.PostAsJsonAsync(
            "/api/v1/attendance/qr/check-in",
            new QrCheckInRequest(null, qrInfo.QrCodeToken, null),
            JsonOptions);
        checkInRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var checkInResult = (await checkInRes.Content.ReadFromJsonAsync<QrCheckInResultDto>(JsonOptions))!;
        checkInResult.StudentId.ShouldBe(stu1.Id);

        // Duplicate QR check-in prevented -> 409 Conflict
        (await studentClient.PostAsJsonAsync(
            "/api/v1/attendance/qr/check-in",
            new QrCheckInRequest(null, qrInfo.QrCodeToken, null),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Conflict);

        // 7. Biometric Device Registration & Idempotent Punch Ingestion
        var sessionDateBio = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1));
        var bioSessRes = await clientA.PostAsJsonAsync(
            "/api/v1/attendance/sessions/bulk",
            new BulkAttendanceSessionRequest(
                null, null, ay.Id, sem.Id, course.Id, branch.Id, section.Id, subject.Id, fac1.Id, lectureHall.Id,
                sessionDateBio, new TimeOnly(11, 0), new TimeOnly(12, 0), "Virtual Memory Lab", StudentSessionAttendanceStatus.Present, null),
            JsonOptions);
        bioSessRes.StatusCode.ShouldBe(HttpStatusCode.Created);

        var bioSessionRes2 = await clientA.PostAsJsonAsync(
            "/api/v1/attendance/sessions/manual",
            new CreateManualAttendanceSessionRequest(
                null, null, ay.Id, sem.Id, course.Id, branch.Id, section.Id, subject.Id, fac1.Id, compLab.Id,
                sessionDateBio, new TimeOnly(14, 0), new TimeOnly(15, 0), "Deadlocks Tutorial",
                [new AttendanceStudentEntryCommand(stu2.Id, StudentSessionAttendanceStatus.Present, null, null)]),
            JsonOptions);
        bioSessionRes2.StatusCode.ShouldBe(HttpStatusCode.Created);

        var dev = (await (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/biometric/devices",
            new CreateBiometricDeviceRequest(null, "BIO-CS-01", "Lab 201 Reader", BiometricProviderType.ZKTeco, "Lab 201 Door", compLab.Id, null, "dev-secret-key"),
            JsonOptions)).Content.ReadFromJsonAsync<BiometricDeviceDto>(JsonOptions))!;

        var punchTimeUtc = new DateTimeOffset(sessionDateBio.Year, sessionDateBio.Month, sessionDateBio.Day, 14, 3, 0, TimeSpan.Zero);
        var ingest1 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/biometric/ingest",
            new IngestBiometricPunchesRequest(null, dev.Id, [new BiometricPunchInputItem("ZK-9001", stu1.StudentIdNumber, punchTimeUtc, "In")]),
            JsonOptions)).Content.ReadFromJsonAsync<BiometricIngestionResultDto>(JsonOptions))!;
        ingest1.NewlyProcessedCount.ShouldBe(1);

        // Replay same biometric punch -> idempotently skipped (0 new, 1 duplicate skipped)
        var ingest2 = (await (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/biometric/ingest",
            new IngestBiometricPunchesRequest(null, dev.Id, [new BiometricPunchInputItem("ZK-9001", stu1.StudentIdNumber, punchTimeUtc, "In")]),
            JsonOptions)).Content.ReadFromJsonAsync<BiometricIngestionResultDto>(JsonOptions))!;
        ingest2.NewlyProcessedCount.ShouldBe(0);
        ingest2.DuplicateSkippedCount.ShouldBe(1);

        // 8. Shortage Alert Evaluation + Student Attendance Correction Request -> Approval -> 100% SIS Recalculation
        // Right now stu1 has 4 sessions: 1 Absent (sess1) + 3 Present (sessToday QR, bioSess bulk, bioSession2 biometric) = 75% (below 80% warning!)
        var alerts = (await (await clientA.PostAsJsonAsync(
            "/api/v1/attendance/shortage-alerts/evaluate",
            new EvaluateShortageAlertsRequest(null, sem.Id, course.Id, true),
            JsonOptions)).Content.ReadFromJsonAsync<List<AttendanceShortageAlertDto>>(JsonOptions))!;
        alerts.Count.ShouldBe(1);
        alerts[0].Severity.ShouldBe(ShortageAlertSeverity.Warning);

        // Student submits correction for sess1 Absent -> Present; Admin approves -> SIS Attendance becomes 100%!
        var corrRes = await studentClient.PostAsJsonAsync(
            "/api/v1/attendance/corrections",
            new SubmitAttendanceCorrectionRequest(null, stu1Record.Id, StudentSessionAttendanceStatus.Present, "Medical excuse certificate submitted", null),
            JsonOptions);
        corrRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var correction = (await corrRes.Content.ReadFromJsonAsync<AttendanceCorrectionDto>(JsonOptions))!;

        (await clientA.PostAsJsonAsync(
            $"/api/v1/attendance/corrections/{correction.Id}/review",
            new ReviewAttendanceCorrectionRequest(null, true, "Medical note verified"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var stu1Updated = (await clientA.GetFromJsonAsync<StudentDetailDto>($"/api/v1/students/{stu1.Id}", JsonOptions))!;
        stu1Updated.AttendancePercentage.ShouldBe(100m);

        // 9. Analytics & Excel Export
        var analytics = await clientA.GetFromJsonAsync<AttendanceAnalyticsDto>("/api/v1/attendance/analytics", JsonOptions);
        analytics!.TotalSessions.ShouldBe(4);
        analytics.CalendarDays.Count.ShouldBeGreaterThanOrEqualTo(3);
        analytics.BySubject.Count.ShouldBe(1);

        var exportRes = await clientA.GetAsync("/api/v1/attendance/reports/export");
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
