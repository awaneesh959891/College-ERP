using System.Security.Cryptography;
using System.Text;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Identity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Persistence.Seeding;

/// <summary>
/// Idempotent Development Demo Data Seeder that populates 2–3 realistic, interconnected
/// records across all ERP modules (Phases 2–18), including real PNG logos/photos and PDF/Excel files.
/// </summary>
public sealed partial class DemoDataDatabaseSeeder(
    CollegeErpDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ITenantExecutionScope tenantExecutionScope,
    ITenantFileStorageService fileStorageService,
    IReportDocumentGenerator reportDocumentGenerator,
    IDateTimeProvider dateTimeProvider,
    IOptions<DemoDataOptions> demoOptions,
    ILogger<DemoDataDatabaseSeeder> logger)
{
    private const string DemoWorkflowStepsJson =
        "[{\"stepOrder\":1,\"stepName\":\"Department Advisor\",\"approverRole\":\"Faculty\",\"slaHours\":24,\"isMandatory\":true},{\"stepOrder\":2,\"stepName\":\"Principal Sign-Off\",\"approverRole\":\"Principal\",\"slaHours\":24,\"isMandatory\":true}]";

    private const string DemoAdmissionFormFieldsJson =
        "[{\"key\":\"statementOfPurpose\",\"label\":\"Statement of Interest\",\"fieldType\":\"textarea\",\"required\":true,\"placeholder\":\"Share your academic interests and goals\",\"options\":null},{\"key\":\"githubUrl\",\"label\":\"Portfolio / GitHub URL\",\"fieldType\":\"text\",\"required\":false,\"placeholder\":\"https://github.com/username\",\"options\":null}]";

    private const string DemoAdmissionRequiredDocsJson =
        "[{\"code\":\"HS_TRANSCRIPT\",\"name\":\"High School Transcript\",\"required\":true,\"acceptedTypes\":\".pdf,.png,.jpg\",\"maxSizeMb\":5},{\"code\":\"GOV_ID\",\"name\":\"Government Photo ID\",\"required\":true,\"acceptedTypes\":\".pdf,.png,.jpg\",\"maxSizeMb\":5},{\"code\":\"REC_LETTER\",\"name\":\"Recommendation Letter\",\"required\":false,\"acceptedTypes\":\".pdf\",\"maxSizeMb\":5}]";

    private sealed record SeededCoreContext(
        College Northstar,
        College Crestview,
        College Horizon,
        ApplicationUser SuperAdmin,
        ApplicationUser NorthstarAdmin,
        ApplicationUser Principal,
        ApplicationUser FacultyElena,
        ApplicationUser FacultyMarcus,
        ApplicationUser StudentAaravUser,
        ApplicationUser StudentMayaUser,
        ApplicationUser ParentRajeshUser,
        ApplicationUser CrestviewAdmin,
        ApplicationUser HorizonAdmin,
        Campus NorthstarMainCampus,
        Campus NorthstarWestCampus,
        Department CseDept,
        Department EceDept,
        Department MbaDept,
        AcademicProgram BTechProg,
        AcademicProgram MTechProg,
        AcademicProgram MbaProg,
        Course BTechCsCourse,
        Course MTechAiCourse,
        Course MbaFinCourse,
        Branch CseBranch,
        Branch EceBranch,
        Branch MbaBranch,
        AcademicYear PrevYear,
        AcademicYear CurrentYear,
        Semester CurrentSem1,
        Semester UpcomingSem2,
        Subject Cs101,
        Subject Cs204,
        Subject Ec102,
        Section CseSectionA,
        Section CseSectionB,
        Building TuringBlock,
        Building AdaHub,
        Classroom RoomTb101,
        Classroom RoomTb204,
        Classroom LabAih1,
        AdmissionCycle Fall2026Cycle,
        AdmissionCycle Spring2027Cycle);

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var opts = demoOptions.Value;
        if (string.IsNullOrWhiteSpace(opts.DefaultPassword) || opts.DefaultPassword.Length < 12)
        {
            logger.LogWarning("Skipped DemoDataDatabaseSeeder because DemoData:DefaultPassword is not configured (min 12 characters).");
            return;
        }

        // Idempotency guard: if showcase tenant & its website exist, skip cleanly
        var existingNorthstarId = await dbContext.Colleges
            .IgnoreQueryFilters()
            .Where(c => !c.IsDeleted && c.Slug == "northstar-tech")
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingNorthstarId.HasValue)
        {
            var hasWebsite = await dbContext.WebsiteSiteConfigurations
                .IgnoreQueryFilters()
                .AnyAsync(w => !w.IsDeleted && w.TenantId == existingNorthstarId.Value, cancellationToken);

            if (hasWebsite)
            {
                await RepairSeededJsonIfNeededAsync(existingNorthstarId.Value, cancellationToken);
                logger.LogInformation("Demo data already present for Northstar Institute of Technology ({CollegeId}); skipping seed.", existingNorthstarId.Value);
                return;
            }
        }

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        logger.LogInformation("Starting full end-to-end Development Demo Data seed across Phases 2–18...");

        var core = await SeedTenantsUsersAdministrationAndAdmissionsAsync(opts.DefaultPassword, now, today, cancellationToken);
        var academics = await SeedStudentsFacultyTimetableAndExamsAsync(core, now, today, cancellationToken);
        await SeedFinanceLmsCampusHrAndPlacementAsync(core, academics, now, today, cancellationToken);
        await SeedNotificationsServicesReportsWebsiteAndSaasAsync(core, academics, now, today, cancellationToken);

        logger.LogInformation("Completed end-to-end Development Demo Data seed cleanly.");
    }

    private async Task<SeededCoreContext> SeedTenantsUsersAdministrationAndAdmissionsAsync(
        string defaultPassword,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken ct)
    {
        var plans = await dbContext.SubscriptionPlans
            .IgnoreQueryFilters()
            .ToDictionaryAsync(p => p.Code.ToUpperInvariant(), ct);

        var starterPlan = plans["STARTER"];
        var growthPlan = plans["GROWTH"];
        var enterprisePlan = plans["ENTERPRISE"];

        // 1. Colleges (Phase 3)
        College northstar;
        College crestview;
        College horizon;

        using (tenantExecutionScope.BeginPlatformScope())
        {
            northstar = await GetOrCreateCollegeAsync(
                code: "NSIT",
                slug: "northstar-tech",
                name: "Northstar Institute of Technology",
                shortName: "Northstar Tech",
                contactName: "Dr. Vikram Deshmukh",
                email: "admin@northstar.edu",
                phone: "+1-415-555-0140",
                city: "San Jose",
                state: "California",
                country: "USA",
                primaryColor: "#2563eb",
                secondaryColor: "#0ea5e9",
                accentColor: "#10b981",
                establishedYear: 1998,
                accreditation: "A++ NAAC / ABET",
                affiliation: "NSIT-UNI-1998",
                websiteUrl: "http://localhost:4200/site/northstar-tech",
                now: now,
                ct: ct);

            crestview = await GetOrCreateCollegeAsync(
                code: "CVAS",
                slug: "crestview-arts",
                name: "Crestview College of Arts & Sciences",
                shortName: "Crestview Arts",
                contactName: "Prof. Claire Bennett",
                email: "admin@crestview.edu",
                phone: "+1-617-555-0188",
                city: "Cambridge",
                state: "Massachusetts",
                country: "USA",
                primaryColor: "#7c3aed",
                secondaryColor: "#0f766e",
                accentColor: "#f59e0b",
                establishedYear: 1964,
                accreditation: "A+ Regional Honors",
                affiliation: "CVAS-NE-1964",
                websiteUrl: "http://localhost:4200/site/crestview-arts",
                now: now,
                ct: ct);

            horizon = await GetOrCreateCollegeAsync(
                code: "HPI",
                slug: "horizon-poly",
                name: "Horizon Polytechnic Institute",
                shortName: "Horizon Poly",
                contactName: "Eng. Samuel Okafor",
                email: "admin@horizon.edu",
                phone: "+1-512-555-0172",
                city: "Austin",
                state: "Texas",
                country: "USA",
                primaryColor: "#059669",
                secondaryColor: "#0284c7",
                accentColor: "#f97316",
                establishedYear: 2012,
                accreditation: "ABET Applied Tech",
                affiliation: "HPI-TX-2012",
                websiteUrl: "http://localhost:4200/site/horizon-poly",
                now: now,
                ct: ct);

            await dbContext.SaveChangesAsync(ct);
        }

        // Upload real PNG logos into tenant storage
        await EnsureCollegeLogoAsync(northstar, "#2563eb", "#0ea5e9", "northstar-logo.png", ct);
        await EnsureCollegeLogoAsync(crestview, "#7c3aed", "#f59e0b", "crestview-logo.png", ct);
        await EnsureCollegeLogoAsync(horizon, "#059669", "#0284c7", "horizon-logo.png", ct);

        // Subscriptions & Campuses & Settings
        Campus northstarMainCampus;
        Campus northstarWestCampus;

        using (tenantExecutionScope.BeginTenantScope(northstar.Id))
        {
            if (!await dbContext.CollegeSubscriptions.AnyAsync(s => s.TenantId == northstar.Id, ct))
            {
                dbContext.CollegeSubscriptions.Add(CollegeSubscription.Create(
                    northstar.Id, enterprisePlan, BillingCycle.Annual, startTrial: false, autoRenew: true, now: now,
                    notes: "Enterprise multi-campus university subscription."));
            }

            northstarMainCampus = Campus.Create(
                northstar.Id, "NS-MAIN", "Main Innovation Campus", "1200 Discovery Way",
                "San Jose", "California", "USA", "95110", "+1-415-555-0140",
                "maincampus@northstar.edu", 6500, isMainCampus: true);
            northstarWestCampus = Campus.Create(
                northstar.Id, "NS-WEST", "Robotics & AI West Wing", "450 Silicon Parkway",
                "Santa Clara", "California", "USA", "95054", "+1-415-555-0145",
                "westwing@northstar.edu", 2200, isMainCampus: false);

            if (!await dbContext.Campuses.AnyAsync(c => c.TenantId == northstar.Id, ct))
            {
                dbContext.Campuses.AddRange(northstarMainCampus, northstarWestCampus);
            }
            else
            {
                var existingCampuses = await dbContext.Campuses.Where(c => c.TenantId == northstar.Id).ToListAsync(ct);
                northstarMainCampus = existingCampuses.First(c => c.IsMainCampus);
                northstarWestCampus = existingCampuses.Last();
            }

            if (!await dbContext.CollegeSettings.AnyAsync(s => s.TenantId == northstar.Id, ct))
            {
                dbContext.CollegeSettings.AddRange(
                    CollegeSetting.Create(northstar.Id, "Academic", "DefaultMinAttendance", "75", "number", "Minimum required attendance percentage.", false),
                    CollegeSetting.Create(northstar.Id, "Admissions", "AutoMeritPublish", "true", "boolean", "Automatically publish merit rank calculations.", false),
                    CollegeSetting.Create(northstar.Id, "Branding", "SupportBannerText", "24x7 Student Helpdesk Enabled", "string", "Campus portal banner.", false));
            }

            await dbContext.SaveChangesAsync(ct);
        }

        using (tenantExecutionScope.BeginTenantScope(crestview.Id))
        {
            if (!await dbContext.CollegeSubscriptions.AnyAsync(s => s.TenantId == crestview.Id, ct))
            {
                dbContext.CollegeSubscriptions.Add(CollegeSubscription.Create(
                    crestview.Id, growthPlan, BillingCycle.Monthly, startTrial: false, autoRenew: true, now: now,
                    notes: "Growth multi-campus subscription."));
            }

            if (!await dbContext.Campuses.AnyAsync(c => c.TenantId == crestview.Id, ct))
            {
                dbContext.Campuses.Add(Campus.Create(
                    crestview.Id, "CV-HILL", "Heritage Hill Campus", "88 Harvard Square",
                    "Cambridge", "Massachusetts", "USA", "02138", "+1-617-555-0188",
                    "hill@crestview.edu", 4200, isMainCampus: true));
            }

            await dbContext.SaveChangesAsync(ct);
        }

        using (tenantExecutionScope.BeginTenantScope(horizon.Id))
        {
            if (!await dbContext.CollegeSubscriptions.AnyAsync(s => s.TenantId == horizon.Id, ct))
            {
                dbContext.CollegeSubscriptions.Add(CollegeSubscription.Create(
                    horizon.Id, starterPlan, BillingCycle.Monthly, startTrial: true, autoRenew: true, now: now,
                    notes: "Starter trial onboarding."));
            }

            if (!await dbContext.Campuses.AnyAsync(c => c.TenantId == horizon.Id, ct))
            {
                dbContext.Campuses.Add(Campus.Create(
                    horizon.Id, "HP-ATX", "Metro Tech Campus", "700 Congress Ave",
                    "Austin", "Texas", "USA", "78701", "+1-512-555-0172",
                    "metro@horizon.edu", 1400, isMainCampus: true));
            }

            await dbContext.SaveChangesAsync(ct);
        }

        // 2. Demo Users (Phase 2)
        var superAdmin = await EnsureUserAsync(
            null, "superadmin@collegeerp.local", "Aria", "Vance", "Platform Super Administrator",
            SystemRoles.PlatformSuperAdmin, defaultPassword, now, ct);

        var northstarAdmin = await EnsureUserAsync(
            northstar.Id, "admin@northstar.edu", "Vikram", "Deshmukh", "College Owner & Chancellor",
            SystemRoles.CollegeOwner, defaultPassword, now, ct);

        var principal = await EnsureUserAsync(
            northstar.Id, "principal@northstar.edu", "Dr. Nandini", "Kulkarni", "Principal",
            SystemRoles.Principal, defaultPassword, now, ct);

        var facultyElena = await EnsureUserAsync(
            northstar.Id, "elena.rostova@northstar.edu", "Elena", "Rostova", "Professor & HOD (CSE)",
            SystemRoles.Faculty, defaultPassword, now, ct);

        var facultyMarcus = await EnsureUserAsync(
            northstar.Id, "marcus.chen@northstar.edu", "Marcus", "Chen", "Associate Professor (Distributed Systems)",
            SystemRoles.Faculty, defaultPassword, now, ct);

        var studentAaravUser = await EnsureUserAsync(
            northstar.Id, "aarav.sharma@northstar.edu", "Aarav", "Sharma", "B.Tech CSE Undergraduate",
            SystemRoles.Student, defaultPassword, now, ct);

        var studentMayaUser = await EnsureUserAsync(
            northstar.Id, "maya.lin@northstar.edu", "Maya", "Lin", "B.Tech CSE Undergraduate",
            SystemRoles.Student, defaultPassword, now, ct);

        var parentRajeshUser = await EnsureUserAsync(
            northstar.Id, "rajesh.sharma@northstar.edu", "Rajesh", "Sharma", "Parent / Guardian",
            SystemRoles.Parent, defaultPassword, now, ct);

        var crestviewAdmin = await EnsureUserAsync(
            crestview.Id, "admin@crestview.edu", "Claire", "Bennett", "College Owner",
            SystemRoles.CollegeOwner, defaultPassword, now, ct);

        var horizonAdmin = await EnsureUserAsync(
            horizon.Id, "admin@horizon.edu", "Samuel", "Okafor", "College Owner",
            SystemRoles.CollegeOwner, defaultPassword, now, ct);

        // 3. College Administration (Phase 4) for Crestview (so public site has departments & courses)
        using (tenantExecutionScope.BeginTenantScope(crestview.Id))
        {
            if (!await dbContext.Departments.AnyAsync(d => d.TenantId == crestview.Id, ct))
            {
                var cvCampus = await dbContext.Campuses.FirstAsync(c => c.TenantId == crestview.Id, ct);
                var litDept = Department.Create(crestview.Id, cvCampus.Id, "LIT", "Department of World Literature", "Literature", "Dr. Hannah Brooks", "lit@crestview.edu", "+1-617-555-0191", "Comparative literature, rhetoric, and creative writing.");
                var econDept = Department.Create(crestview.Id, cvCampus.Id, "ECON", "Department of Economics & Policy", "Economics", "Prof. David Alvarez", "econ@crestview.edu", "+1-617-555-0192", "Quantitative economics, global policy, and behavioral finance.");
                dbContext.Departments.AddRange(litDept, econDept);

                var baLit = AcademicProgram.Create(crestview.Id, litDept.Id, "BA-LIT", "Bachelor of Arts in Literature", DegreeLevel.Undergraduate, 3, 6, 120, "Honors undergraduate degree in global literature.");
                var bsEcon = AcademicProgram.Create(crestview.Id, econDept.Id, "BS-ECON", "Bachelor of Science in Economics", DegreeLevel.Undergraduate, 4, 8, 136, "Quantitative policy and econometrics track.");
                dbContext.AcademicPrograms.AddRange(baLit, bsEcon);

                dbContext.Courses.AddRange(
                    Course.Create(crestview.Id, baLit.Id, "BA-LIT-HONS", "B.A. (Hons) World Literature & Media", "Writing studio and critical humanities.", CourseDeliveryMode.FullTime, 90),
                    Course.Create(crestview.Id, bsEcon.Id, "BS-ECON-DATA", "B.S. Economics & Data Policy", "Econometrics, macro policy, and analytics.", CourseDeliveryMode.FullTime, 120));

                await dbContext.SaveChangesAsync(ct);
            }
        }

        // 3b. College Administration (Phase 4) & Admissions (Phase 5) for Northstar
        Department cseDept, eceDept, mbaDept;
        AcademicProgram bTechProg, mTechProg, mbaProg;
        Course bTechCsCourse, mTechAiCourse, mbaFinCourse;
        Branch cseBranch, eceBranch, mbaBranch;
        AcademicYear prevYear, currentYear;
        Semester currentSem1, upcomingSem2;
        Subject cs101, cs204, ec102;
        Section cseSectionA, cseSectionB;
        Building turingBlock, adaHub;
        Classroom roomTb101, roomTb204, labAih1;
        AdmissionCycle fall2026Cycle, spring2027Cycle;

        using (tenantExecutionScope.BeginTenantScope(northstar.Id))
        {
            cseDept = Department.Create(northstar.Id, northstarMainCampus.Id, "CSE", "Computer Science & Engineering", "CSE", "Dr. Elena Rostova", "cse@northstar.edu", "+1-415-555-0201", "AI, Distributed Systems, Cybersecurity, and Cloud Engineering.");
            eceDept = Department.Create(northstar.Id, northstarMainCampus.Id, "ECE", "Electronics & Robotics Engineering", "ECE", "Dr. Priya Nair", "ece@northstar.edu", "+1-415-555-0202", "VLSI, Embedded Systems, IoT, and Autonomous Robotics.");
            mbaDept = Department.Create(northstar.Id, northstarWestCampus.Id, "MGMT", "School of Technology Management", "Management", "Prof. Jonathan Wells", "mgmt@northstar.edu", "+1-415-555-0203", "Product Strategy, FinTech, and Digital Operations.");
            dbContext.Departments.AddRange(cseDept, eceDept, mbaDept);

            bTechProg = AcademicProgram.Create(northstar.Id, cseDept.Id, "BTECH", "Bachelor of Technology", DegreeLevel.Undergraduate, 4, 8, 160, "Four-year ABET-aligned engineering program.");
            mTechProg = AcademicProgram.Create(northstar.Id, eceDept.Id, "MTECH", "Master of Technology", DegreeLevel.Postgraduate, 2, 4, 72, "Research-intensive graduate engineering track.");
            mbaProg = AcademicProgram.Create(northstar.Id, mbaDept.Id, "MBA", "Master of Business Administration", DegreeLevel.Postgraduate, 2, 4, 80, "Executive technology management and analytics MBA.");
            dbContext.AcademicPrograms.AddRange(bTechProg, mTechProg, mbaProg);

            bTechCsCourse = Course.Create(northstar.Id, bTechProg.Id, "BTECH-CSE", "B.Tech Computer Science & Engineering", "Core systems, algorithms, cloud architecture, and AI capstone.", CourseDeliveryMode.FullTime, 180);
            mTechAiCourse = Course.Create(northstar.Id, mTechProg.Id, "MTECH-ROB", "M.Tech Autonomous Robotics & AI", "Control theory, perception, and embedded intelligence.", CourseDeliveryMode.FullTime, 60);
            mbaFinCourse = Course.Create(northstar.Id, mbaProg.Id, "MBA-TECH", "MBA in FinTech & Product Leadership", "Venture finance, product discovery, and enterprise SaaS.", CourseDeliveryMode.Hybrid, 90);
            dbContext.Courses.AddRange(bTechCsCourse, mTechAiCourse, mbaFinCourse);

            cseBranch = Branch.Create(northstar.Id, bTechCsCourse.Id, cseDept.Id, "CSE-AI", "Computer Science (AI & Cloud)", "Distributed AI Systems", 120);
            eceBranch = Branch.Create(northstar.Id, mTechAiCourse.Id, eceDept.Id, "ECE-ROB", "Robotics & Embedded Systems", "Autonomous Systems", 60);
            mbaBranch = Branch.Create(northstar.Id, mbaFinCourse.Id, mbaDept.Id, "MBA-FIN", "FinTech & Analytics", "Enterprise Product Management", 90);
            dbContext.Branches.AddRange(cseBranch, eceBranch, mbaBranch);

            prevYear = AcademicYear.Create(northstar.Id, "AY-2025-26", "Academic Year 2025–2026", new DateOnly(2025, 8, 15), new DateOnly(2026, 6, 30), isCurrent: false, AcademicPeriodStatus.Completed);
            currentYear = AcademicYear.Create(northstar.Id, "AY-2026-27", "Academic Year 2026–2027", new DateOnly(2026, 8, 15), new DateOnly(2027, 6, 30), isCurrent: true, AcademicPeriodStatus.Active);
            dbContext.AcademicYears.AddRange(prevYear, currentYear);

            currentSem1 = Semester.Create(northstar.Id, currentYear.Id, "SEM-FALL-26", "Fall 2026 Semester", 1, new DateOnly(2026, 8, 17), new DateOnly(2026, 12, 22), new DateOnly(2026, 9, 5), new DateOnly(2026, 12, 7), isCurrent: true, AcademicPeriodStatus.Active);
            upcomingSem2 = Semester.Create(northstar.Id, currentYear.Id, "SEM-SPR-27", "Spring 2027 Semester", 2, new DateOnly(2027, 1, 18), new DateOnly(2027, 5, 28), new DateOnly(2027, 2, 1), new DateOnly(2027, 5, 10), isCurrent: false, AcademicPeriodStatus.Planned);
            dbContext.Semesters.AddRange(currentSem1, upcomingSem2);

            cs101 = Subject.Create(northstar.Id, cseDept.Id, cseBranch.Id, 1, "CS101", "Data Structures & Algorithms", SubjectType.Theory, 4.0m, 100, 40, 4, isElective: false);
            cs204 = Subject.Create(northstar.Id, cseDept.Id, cseBranch.Id, 1, "CS204", "Cloud & Distributed Systems", SubjectType.Theory, 4.0m, 100, 40, 4, isElective: false);
            ec102 = Subject.Create(northstar.Id, eceDept.Id, eceBranch.Id, 1, "EC102", "Embedded Systems & Robotics Lab", SubjectType.Lab, 3.0m, 100, 40, 3, isElective: true);
            dbContext.Subjects.AddRange(cs101, cs204, ec102);

            turingBlock = Building.Create(northstar.Id, northstarMainCampus.Id, "BLK-TUR", "Turing Academic Block", 5, BuildingBlockType.Academic, "Central quad north side");
            adaHub = Building.Create(northstar.Id, northstarWestCampus.Id, "BLK-ADA", "Ada Innovation Hub", 4, BuildingBlockType.Laboratory, "Robotics & AI cleanroom wing");
            dbContext.Buildings.AddRange(turingBlock, adaHub);

            roomTb101 = Classroom.Create(northstar.Id, turingBlock.Id, "TB-101", "Turing Lecture Hall 101", 1, ClassroomType.SmartClass, 80, true, true, true);
            roomTb204 = Classroom.Create(northstar.Id, turingBlock.Id, "TB-204", "Systems Seminar Studio 204", 2, ClassroomType.SeminarRoom, 60, true, true, true);
            labAih1 = Classroom.Create(northstar.Id, adaHub.Id, "AIH-LAB1", "Distributed Cloud & Robotics Lab", 1, ClassroomType.ComputerLab, 45, true, true, true);
            dbContext.Classrooms.AddRange(roomTb101, roomTb204, labAih1);

            cseSectionA = Section.Create(northstar.Id, cseBranch.Id, currentYear.Id, currentSem1.Id, "CSE-A", "CSE Honors Section A", 60, "Dr. Elena Rostova", roomTb101.Id);
            cseSectionB = Section.Create(northstar.Id, cseBranch.Id, currentYear.Id, currentSem1.Id, "CSE-B", "CSE Honors Section B", 60, "Prof. Marcus Chen", roomTb204.Id);
            dbContext.Sections.AddRange(cseSectionA, cseSectionB);

            dbContext.Holidays.AddRange(
                Holiday.Create(northstar.Id, currentYear.Id, northstarMainCampus.Id, "Founders Innovation Day", new DateOnly(2026, 10, 14), null, HolidayType.Institutional, true, "Annual university founders commemoration."),
                Holiday.Create(northstar.Id, currentYear.Id, null, "Thanksgiving Academic Recess", new DateOnly(2026, 11, 26), new DateOnly(2026, 11, 28), HolidayType.AcademicBreak, true, "Campus-wide fall recess."),
                Holiday.Create(northstar.Id, currentYear.Id, null, "Winter Solstice Break", new DateOnly(2026, 12, 24), new DateOnly(2027, 1, 3), HolidayType.AcademicBreak, true, "End-of-year holiday break."));

            dbContext.WorkingDayConfigs.AddRange(
                WorkingDayConfig.Create(northstar.Id, northstarMainCampus.Id, 1, true, false, "08:30", "17:00", "Regular academic Monday"),
                WorkingDayConfig.Create(northstar.Id, northstarMainCampus.Id, 2, true, false, "08:30", "17:00", "Regular academic Tuesday"),
                WorkingDayConfig.Create(northstar.Id, northstarMainCampus.Id, 6, true, true, "09:00", "13:00", "Half-day lab & club workshops"));

            dbContext.AcademicCalendarEvents.AddRange(
                AcademicCalendarEvent.Create(northstar.Id, currentYear.Id, currentSem1.Id, "Fall 2026 Convocation & Orientation", CalendarEventType.Orientation, new DateOnly(2026, 8, 17), new DateOnly(2026, 8, 19), "Welcome week for incoming engineering & MBA cohorts.", true),
                AcademicCalendarEvent.Create(northstar.Id, currentYear.Id, currentSem1.Id, "Mid-Semester Project Expo", CalendarEventType.Workshop, new DateOnly(2026, 10, 22), new DateOnly(2026, 10, 23), "Live student demos in Turing Block.", true),
                AcademicCalendarEvent.Create(northstar.Id, currentYear.Id, currentSem1.Id, "End-Semester Final Examinations", CalendarEventType.FinalExam, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 19), "Theory and practical assessments.", true));

            dbContext.CollegeNotices.AddRange(
                CollegeNotice.Create(northstar.Id, northstarMainCampus.Id, cseDept.Id, "Fall 2026 Hackathon Registrations Open", "Teams of up to 4 students can register for the 36-hour AI & Cloud Hackathon in Ada Innovation Hub.", NoticeCategory.Events, NoticePriority.High, NoticeAudience.Students, now.AddDays(30), isPinned: true, isPublished: true, now: now),
                CollegeNotice.Create(northstar.Id, northstarMainCampus.Id, null, "Library Extended Hours During Exam Weeks", "Central Innovation Library stays open until 11:30 PM from Dec 1 through Dec 20.", NoticeCategory.Academic, NoticePriority.Normal, NoticeAudience.All, now.AddDays(45), isPinned: false, isPublished: true, now: now),
                CollegeNotice.Create(northstar.Id, northstarWestCampus.Id, null, "Shuttle Route NS-2 Express Timing Update", "Morning express shuttle departs 10 minutes earlier effective next Monday.", NoticeCategory.Administrative, NoticePriority.Normal, NoticeAudience.Students, now.AddDays(20), isPinned: false, isPublished: true, now: now));

            dbContext.DocumentTemplates.AddRange(
                DocumentTemplate.Create(northstar.Id, "TPL-BONAFIDE", "Student Bonafide Certificate", DocumentTemplateCategory.Certificate, "Bonafide Enrollment Confirmation", "This is to certify that {{StudentName}} (ID: {{StudentId}}) is a bonafide student of {{CourseName}}.", "StudentName,StudentId,CourseName", true),
                DocumentTemplate.Create(northstar.Id, "TPL-OFFER", "Admission Offer Letter", DocumentTemplateCategory.Offer, "Offer of Admission — {{CourseName}}", "Congratulations {{ApplicantName}}, you are offered a seat in {{CourseName}}.", "ApplicantName,CourseName,FeeDueDate", true));

            dbContext.ApprovalWorkflows.Add(
                ApprovalWorkflow.Create(northstar.Id, "WF-BONAFIDE", "Two-Tier Certificate Approval", WorkflowModule.DocumentIssue, "Department Advisor -> Registrar", DemoWorkflowStepsJson, true));

            // 4. Admission Management (Phase 5)
            fall2026Cycle = AdmissionCycle.Create(
                northstar.Id, currentYear.Id, "FALL-2026-UG", "Fall 2026 Undergraduate Admissions",
                "Applications open for B.Tech Computer Science, AI & Robotics cohorts with merit scholarships up to 50%.",
                today.AddDays(-30), today.AddDays(60), 50m, 1500m, "USD", 70m,
                requiresEntranceExam: true, requiresCounseling: true,
                workflowStagesJson: "[]",
                studentIdPrefix: "NSIT26", isPublished: true, isActive: true);

            spring2027Cycle = AdmissionCycle.Create(
                northstar.Id, currentYear.Id, "SPR-2027-PG", "Spring 2027 Postgraduate & MBA Intake",
                "Graduate admissions for M.Tech Robotics & AI and MBA in FinTech Leadership.",
                today.AddDays(-10), today.AddDays(90), 75m, 2000m, "USD", 65m,
                requiresEntranceExam: false, requiresCounseling: true,
                workflowStagesJson: "[]",
                studentIdPrefix: "NSIT27P", isPublished: true, isActive: true);
            dbContext.AdmissionCycles.AddRange(fall2026Cycle, spring2027Cycle);

            dbContext.AdmissionFormConfigs.Add(
                AdmissionFormConfig.Create(
                    northstar.Id, fall2026Cycle.Id, "UG Engineering Standard Application Form",
                    DemoAdmissionFormFieldsJson,
                    DemoAdmissionRequiredDocsJson,
                    "Ensure scanned transcripts are legible PDFs or PNGs under 5 MB.", true));

            dbContext.AdmissionQuotaRules.AddRange(
                AdmissionQuotaRule.Create(northstar.Id, fall2026Cycle.Id, bTechCsCourse.Id, cseBranch.Id, ReservationCategory.General, 80, 65m, 75m, 65m, 22, true),
                AdmissionQuotaRule.Create(northstar.Id, fall2026Cycle.Id, bTechCsCourse.Id, cseBranch.Id, ReservationCategory.EWS, 20, 15m, 70m, 60m, 23, true),
                AdmissionQuotaRule.Create(northstar.Id, fall2026Cycle.Id, bTechCsCourse.Id, cseBranch.Id, ReservationCategory.NRI, 20, 20m, 70m, 55m, 24, true));

            var exam1 = EntranceExam.Create(
                northstar.Id, fall2026Cycle.Id, bTechCsCourse.Id, "NSAT-2026", "Northstar Scholastic Aptitude Test 2026",
                today.AddDays(14), "10:00", 120, "Turing Block Hall 101 & Online Proctored", 100m, 55m, 40m,
                EntranceExamStatus.Scheduled, "Carry government photo ID and calculator.");
            dbContext.EntranceExams.Add(exam1);

            var counsel1 = CounselingSession.Create(
                northstar.Id, fall2026Cycle.Id, "CSE Specialization & Scholarship Counseling",
                today.AddDays(21), "10:00", "16:00", "Turing Block Conference Suite / Zoom",
                "Dr. Elena Rostova", 40, CounselingSessionStatus.Open, "Bring original academic marksheets.");
            dbContext.CounselingSessions.Add(counsel1);

            // 3 Applications across lifecycle stages
            var appSubmitted = AdmissionApplication.Create(
                northstar.Id, fall2026Cycle.Id, "APP-2026-0001", IdentityHelpers.HashToken("NSIT-2026-TRK1"),
                "Liam", "Patel", "liam.patel@applicant.edu", "+1-415-555-0801", new DateOnly(2008, 4, 12),
                "Male", "742 Oakridge Ave", "Fremont", "California", "USA", "Suresh Patel", "+1-415-555-0800",
                ReservationCategory.General, "High School Diploma (STEM)", "Mission San Jose High", "CA State Board",
                91.5m, 2026, bTechCsCourse.Id, cseBranch.Id, mTechAiCourse.Id, null,
                "{\"statementOfPurpose\":\"Passionate about distributed systems and cloud-native architecture.\"}",
                submitImmediately: true, now: now.AddDays(-4));
            appSubmitted.MarkPayment(PaymentPurpose.ApplicationFee);

            var appOffer = AdmissionApplication.Create(
                northstar.Id, fall2026Cycle.Id, "APP-2026-0002", IdentityHelpers.HashToken("NSIT-2026-TRK2"),
                "Chloe", "Nguyen", "chloe.nguyen@applicant.edu", "+1-415-555-0802", new DateOnly(2008, 7, 25),
                "Female", "210 Pinecrest Blvd", "Cupertino", "California", "USA", "Minh Nguyen", "+1-415-555-0890",
                ReservationCategory.General, "High School Diploma (AP CS)", "Monta Vista High", "CA State Board",
                95.2m, 2026, bTechCsCourse.Id, cseBranch.Id, null, null,
                "{\"statementOfPurpose\":\"Built open-source robotics telemetry tools in high school.\"}",
                submitImmediately: true, now: now.AddDays(-12));
            appOffer.MarkPayment(PaymentPurpose.ApplicationFee);
            appOffer.SetEligibility(true, "Meets honors merit threshold.", true);
            appOffer.UpdateMerit(92.0m, 93.8m, 2, moveToMeritStage: true);
            appOffer.Approve(now.AddDays(-6), "Approved for Fall 2026 Honors Cohort.");
            appOffer.SetStage(AdmissionStage.OfferIssued, "Merit offer letter issued.");

            var appEnrolled = AdmissionApplication.Create(
                northstar.Id, fall2026Cycle.Id, "APP-2026-0003", IdentityHelpers.HashToken("NSIT-2026-TRK3"),
                "Aarav", "Sharma", "aarav.sharma@northstar.edu", "+1-415-555-0803", new DateOnly(2007, 11, 8),
                "Male", "901 Bayview Terrace", "San Jose", "California", "USA", "Rajesh Sharma", "+1-415-555-0811",
                ReservationCategory.General, "High School Honors (Math & CS)", "Palo Alto High", "CA State Board",
                96.4m, 2026, bTechCsCourse.Id, cseBranch.Id, null, null,
                "{\"statementOfPurpose\":\"Focused on AI safety and scalable ERP architectures.\"}",
                submitImmediately: true, now: now.AddDays(-20));
            appEnrolled.MarkPayment(PaymentPurpose.ApplicationFee);
            appEnrolled.SetEligibility(true, "Verified top-decile STEM transcript.", true);
            appEnrolled.UpdateMerit(95.0m, 95.8m, 1, moveToMeritStage: true);
            appEnrolled.Approve(now.AddDays(-15), "Rank #1 Merit Admit");
            appEnrolled.MarkPayment(PaymentPurpose.AdmissionFee);
            appEnrolled.CompleteEnrollment("NSIT26-0001", cseSectionA.Id, now.AddDays(-10));

            dbContext.AdmissionApplications.AddRange(appSubmitted, appOffer, appEnrolled);

            var seatOffer = SeatAllocation.CreateAllocated(
                northstar.Id, fall2026Cycle.Id, appOffer.Id, bTechCsCourse.Id, cseBranch.Id,
                ReservationCategory.General, 2, now.AddDays(-6), now.AddDays(14), "Rank #2 CSE Honors Allocation");
            var seatEnrolled = SeatAllocation.CreateAllocated(
                northstar.Id, fall2026Cycle.Id, appEnrolled.Id, bTechCsCourse.Id, cseBranch.Id,
                ReservationCategory.General, 1, now.AddDays(-15), now.AddDays(10), "Rank #1 CSE Honors Confirmed");
            seatEnrolled.Confirm();
            dbContext.SeatAllocations.AddRange(seatOffer, seatEnrolled);

            var offerLetter = AdmissionOfferLetter.Create(
                northstar.Id, appOffer.Id, seatOffer.Id, "OFR-2026-0002", "TPL-OFFER",
                "Offer of Admission — B.Tech Computer Science & Engineering",
                "Dear Chloe Nguyen, Congratulations! You have been selected for Fall 2026 admission to Northstar Institute of Technology.",
                "Annual Tuition: $12,000 USD (25% Merit Scholarship Applied)", now.AddDays(14), now.AddDays(-6));
            dbContext.AdmissionOfferLetters.Add(offerLetter);

            dbContext.EnrolledStudentRecords.Add(EnrolledStudentRecord.Create(
                northstar.Id, appEnrolled.Id, "NSIT26-0001", "Aarav", "Sharma", "aarav.sharma@northstar.edu",
                "+1-415-555-0803", currentYear.Id, bTechCsCourse.Id, cseBranch.Id, cseSectionA.Id,
                ReservationCategory.General, today.AddDays(-10), now.AddDays(-10)));

            dbContext.AdmissionApplicationHistories.AddRange(
                AdmissionApplicationHistory.Create(northstar.Id, appSubmitted.Id, AdmissionStage.Draft, AdmissionStage.Submitted, "Submitted", "Online portal application submitted.", "Liam Patel", now.AddDays(-4)),
                AdmissionApplicationHistory.Create(northstar.Id, appOffer.Id, AdmissionStage.Approved, AdmissionStage.OfferIssued, "Offer Issued", "Merit rank #2 offer dispatched.", "Dr. Nandini Kulkarni", now.AddDays(-6)),
                AdmissionApplicationHistory.Create(northstar.Id, appEnrolled.Id, AdmissionStage.FeePaid, AdmissionStage.Enrolled, "Enrolled", "Student ID NSIT26-0001 generated.", "Dr. Nandini Kulkarni", now.AddDays(-10)));

            await dbContext.SaveChangesAsync(ct);
        }

        return new SeededCoreContext(
            northstar, crestview, horizon,
            superAdmin, northstarAdmin, principal, facultyElena, facultyMarcus,
            studentAaravUser, studentMayaUser, parentRajeshUser, crestviewAdmin, horizonAdmin,
            northstarMainCampus, northstarWestCampus,
            cseDept, eceDept, mbaDept,
            bTechProg, mTechProg, mbaProg,
            bTechCsCourse, mTechAiCourse, mbaFinCourse,
            cseBranch, eceBranch, mbaBranch,
            prevYear, currentYear, currentSem1, upcomingSem2,
            cs101, cs204, ec102,
            cseSectionA, cseSectionB,
            turingBlock, adaHub,
            roomTb101, roomTb204, labAih1,
            fall2026Cycle, spring2027Cycle);
    }

    private async Task<College> GetOrCreateCollegeAsync(
        string code,
        string slug,
        string name,
        string shortName,
        string contactName,
        string email,
        string phone,
        string city,
        string state,
        string country,
        string primaryColor,
        string secondaryColor,
        string accentColor,
        int establishedYear,
        string accreditation,
        string affiliation,
        string websiteUrl,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var existing = await dbContext.Colleges
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Slug == slug, ct);

        if (existing is not null)
        {
            return existing;
        }

        var college = College.Register(
            Guid.Empty, code, slug, name, shortName, contactName, email, phone, city, state, country, startAsOnboarding: false);
        college.UpdateProfile(name, shortName, affiliation, accreditation, establishedYear, websiteUrl);
        college.UpdateContact(contactName, email, $"support@{slug.Split('-')[0]}.edu", phone, $"100 {shortName} Blvd", null, city, state, country, "94000");
        college.UpdateBranding(primaryColor, secondaryColor, accentColor, "system", null, null);
        college.Approve(now, "system-demo-seed", activateImmediately: true);

        dbContext.Colleges.Add(college);
        return college;
    }

    private async Task EnsureCollegeLogoAsync(College college, string primaryHex, string accentHex, string fileName, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(college.LogoStorageKey))
        {
            return;
        }

        var pngBytes = ProceduralPngGenerator.GenerateCollegeLogoPng(primaryHex, accentHex, size: 256);
        using var scope = tenantExecutionScope.BeginTenantScope(college.Id);
        using var stream = new MemoryStream(pngBytes);
        var stored = await fileStorageService.SaveAsync(college.Id, "logos", fileName, "image/png", stream, ct);
        college.SetLogo(stored.StorageKey, stored.FileName, stored.ContentType);
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task<ApplicationUser> EnsureUserAsync(
        Guid? tenantId,
        string email,
        string firstName,
        string lastName,
        string jobTitle,
        string roleName,
        string password,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail.ToUpperInvariant(), ct);

        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, roleName))
            {
                await userManager.AddToRoleAsync(existing, roleName);
            }

            return existing;
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = firstName,
            LastName = lastName,
            JobTitle = jobTitle,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = now,
            PasswordChangedAtUtc = now
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to seed demo user '{normalizedEmail}': {string.Join("; ", createResult.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, roleName);
        await IdentityHelpers.RecordPasswordHistoryAsync(dbContext, user.Id, user.PasswordHash, now, 5, ct);
        return user;
    }

    private async Task RepairSeededJsonIfNeededAsync(Guid tenantId, CancellationToken ct)
    {
        using var scope = tenantExecutionScope.BeginTenantScope(tenantId);
        var updated = false;

        var formConfigs = await dbContext.AdmissionFormConfigs
            .Where(f => f.TenantId == tenantId && !f.IsDeleted)
            .ToListAsync(ct);

        foreach (var fc in formConfigs)
        {
            if (fc.RequiredDocumentsJson.Contains("\"High School Transcript\"", StringComparison.Ordinal)
                && !fc.RequiredDocumentsJson.Contains("\"acceptedTypes\"", StringComparison.Ordinal))
            {
                fc.Update(fc.Name, DemoAdmissionFormFieldsJson, DemoAdmissionRequiredDocsJson, fc.Instructions, fc.IsActive);
                updated = true;
            }
        }

        var workflows = await dbContext.ApprovalWorkflows
            .Where(w => w.TenantId == tenantId && !w.IsDeleted)
            .ToListAsync(ct);

        foreach (var wf in workflows)
        {
            if (wf.StepsJson.Contains("\"step\":", StringComparison.Ordinal)
                && !wf.StepsJson.Contains("\"stepOrder\":", StringComparison.Ordinal))
            {
                wf.Update(wf.Name, wf.Module, wf.Description, DemoWorkflowStepsJson, wf.IsActive);
                updated = true;
            }
        }

        if (updated)
        {
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Repaired legacy JSON fields on seeded Northstar demo records ({TenantId}).", tenantId);
        }
    }

    private static string HashSha256Hex(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
