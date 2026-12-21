using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Reporting.Dtos;
using CollegeERP.Domain.Notifications;
using CollegeERP.Domain.Reporting;
using CollegeERP.Domain.SaasPlatform;
using CollegeERP.Domain.Services;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Domain.Website;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Persistence.Seeding;

public sealed partial class DemoDataDatabaseSeeder
{
    private async Task SeedNotificationsServicesReportsWebsiteAndSaasAsync(
        SeededCoreContext core,
        SeededAcademicsContext academics,
        DateTimeOffset now,
        DateOnly today,
        CancellationToken ct)
    {
        var nsId = core.Northstar.Id;
        var cvId = core.Crestview.Id;

        var plans = await dbContext.SubscriptionPlans
            .IgnoreQueryFilters()
            .ToDictionaryAsync(p => p.Code.ToUpperInvariant(), ct);
        var enterprisePlan = plans["ENTERPRISE"];
        var growthPlan = plans["GROWTH"];
        var starterPlan = plans["STARTER"];

        using (tenantExecutionScope.BeginTenantScope(nsId))
        {
            // 1. Notifications & Automation Engine (Phase 14)
            dbContext.NotificationTemplates.AddRange(
                NotificationTemplate.Create(nsId, "TPL-FEE-DUE", "Semester Fee Reminder", NotificationEventType.FeeReminder, NotificationChannel.Email, "Fee Reminder: {{InvoiceNumber}}", "Dear {{StudentName}}, your semester invoice {{InvoiceNumber}} has an upcoming due date."),
                NotificationTemplate.Create(nsId, "TPL-RES-PUB", "Examination Results Published", NotificationEventType.ResultPublished, NotificationChannel.InApp, "Fall 2026 Results Live", "Hello {{StudentName}}, your Fall 2026 grade card (SGPA {{Sgpa}}) is now available in the portal."),
                NotificationTemplate.Create(nsId, "TPL-ADM-NEW", "Admissions Welcome Notice", NotificationEventType.AdmissionUpdate, NotificationChannel.Email, "Welcome to Northstar Tech", "Your application {{ApplicationNumber}} has been received."));

            dbContext.TenantChannelConfigurations.AddRange(
                TenantChannelConfiguration.Create(nsId, NotificationChannel.InApp, true, true, "SignalRRealtimeHub", "portal@northstar.edu", 3, 5, 50000),
                TenantChannelConfiguration.Create(nsId, NotificationChannel.Email, true, true, "SmtpRelay", "noreply@northstar.edu", 3, 15, 25000));

            var notif1 = NotificationMessage.Create(nsId, "seed-notif-1", null, NotificationEventType.ResultPublished, NotificationChannel.InApp, NotificationPriority.High, core.StudentAaravUser.Id, "aarav.sharma@northstar.edu", "Aarav Sharma", "Fall 2026 End-Semester Results Published", "Your official grade card GC-FALL26-0001 (SGPA 9.50) has been published.", "/exams", null, now.AddHours(-6));
            notif1.MarkDelivered("INAPP-001", now.AddHours(-6));

            var notif2 = NotificationMessage.Create(nsId, "seed-notif-2", null, NotificationEventType.CollegeAnnouncement, NotificationChannel.InApp, NotificationPriority.Normal, core.ParentRajeshUser.Id, "rajesh.sharma@northstar.edu", "Rajesh Sharma", "Parent-Faculty Meeting Confirmed", "Your meeting with Dr. Elena Rostova is confirmed for next week.", "/portal/parent", null, now.AddHours(-4));
            notif2.MarkDelivered("INAPP-002", now.AddHours(-4));

            var notif3 = NotificationMessage.Create(nsId, "seed-notif-3", null, NotificationEventType.AdmissionUpdate, NotificationChannel.InApp, NotificationPriority.High, core.NorthstarAdmin.Id, "admin@northstar.edu", "Dr. Vikram Deshmukh", "New Fall 2026 Application Submitted", "Applicant Liam Patel submitted APP-2026-0001 for B.Tech CSE.", "/admissions", null, now.AddHours(-2));
            notif3.MarkDelivered("INAPP-003", now.AddHours(-2));

            dbContext.NotificationMessages.AddRange(notif1, notif2, notif3);

            dbContext.ScheduledAutomationJobs.Add(
                ScheduledAutomationJob.Create(nsId, "JOB-WEEKLY-ATTENDANCE", "Weekly Attendance Shortage Digest", NotificationEventType.AttendanceAlert, "InApp,Email", "Every Monday 08:00 UTC", 10080, now.AddDays(3), "TPL-FEE-DUE", "{\"thresholdPercent\":75}", true));

            // 2. Parent Portal & Student Services + QR Certificates (Phase 15)
            dbContext.ParentStudentLinks.Add(
                ParentStudentLink.Create(nsId, core.ParentRajeshUser.Id, "rajesh.sharma@northstar.edu", "Rajesh Sharma", academics.Aarav.Id, "Father", true, true, true));

            var pMsg = ParentFacultyMessage.Create(nsId, academics.Aarav.Id, core.ParentRajeshUser.Id, "Rajesh Sharma", academics.Elena.Id, "Dr. Elena Rostova", "Fall 2026 Honors Research Track Inquiry", "Hello Dr. Rostova, Aarav is interested in joining the distributed systems undergraduate research lab next semester.", now.AddDays(-3));
            pMsg.Reply("Hello Rajesh, Aarav has demonstrated top performance in CS101 and CS204. I would be delighted to sponsor his Spring 2027 lab application.", "Dr. Elena Rostova", false, now.AddDays(-2));
            dbContext.ParentFacultyMessages.Add(pMsg);

            var pMeet = ParentMeetingRequest.Create(nsId, academics.Aarav.Id, core.ParentRajeshUser.Id, "Rajesh Sharma", academics.Elena.Id, "Dr. Elena Rostova", "Undergraduate Honors Mentorship Discussion", "Reviewing spring electives and internship timeline.", now.AddDays(5), "Video Call");
            pMeet.Respond(ParentMeetingStatus.Confirmed, now.AddDays(5), "https://meet.northstar.edu/parent-rostova", "Confirmed for 15-minute advising check-in.", "Dr. Elena Rostova", now.AddDays(-1));
            dbContext.ParentMeetingRequests.Add(pMeet);

            var bonChain = ServiceApprovalChain.Create(nsId, "CHAIN-BONAFIDE", "Standard Certificate Approval Chain", StudentServiceType.BonafideCertificate, "Faculty Advisor followed by Registrar.", true, true);
            bonChain.AddStep(1, "Advisor Verification", "Faculty", "Department Office", 24);
            bonChain.AddStep(2, "Registrar Sign-Off", "Principal", "Academic Registrar", 24);
            dbContext.ServiceApprovalChains.Add(bonChain);

            var srvReq1 = StudentServiceRequest.Create(nsId, "SRV-2026-0001", academics.Aarav.Id, core.StudentAaravUser.Id, "Aarav Sharma", StudentServiceType.BonafideCertificate, bonChain.Id, "Passport & summer internship verification", "Issued for Acme Cloud Systems onboarding.", "Acme Cloud Systems", null, null, 2, now.AddDays(-7));
            srvReq1.AddApprovalStep(1, "Advisor Verification", "Faculty", "Department Office");
            srvReq1.AddApprovalStep(2, "Registrar Sign-Off", "Principal", "Academic Registrar");
            var log1 = srvReq1.RecordStepDecision(1, ApprovalStepDecision.Approved, core.FacultyElena.Id, "elena.rostova@northstar.edu", "Faculty", "Enrollment & attendance verified.", now.AddDays(-6));
            var log2 = srvReq1.RecordStepDecision(2, ApprovalStepDecision.Approved, core.Principal.Id, "principal@northstar.edu", "Principal", "Approved for bonafide issuance.", now.AddDays(-5));

            var cert1 = VerifiableStudentCertificate.Issue(
                nsId, srvReq1.Id, academics.Aarav.Id, StudentServiceType.BonafideCertificate,
                "CERT-NSIT-2026-001", "NSIT-BON-2026-001",
                "http://localhost:4200/verify-certificate/NSIT-BON-2026-001",
                "Aarav Sharma", "NSIT26-0001", "B.Tech Computer Science & Engineering",
                "Northstar Institute of Technology",
                "Verified full-time active undergraduate student in Fall 2026 Honors Cohort (CGPA 9.25).",
                "Dr. Nandini Kulkarni", now.AddDays(-5), now.AddYears(1));
            srvReq1.AttachIssuedCertificate(cert1.Id, now.AddDays(-5));

            var cert2 = VerifiableStudentCertificate.Issue(
                nsId, null, academics.Maya.Id, StudentServiceType.MigrationCertificate,
                "CERT-NSIT-2026-002", "NSIT-TRN-2026-002",
                "http://localhost:4200/verify-certificate/NSIT-TRN-2026-002",
                "Maya Lin", "NSIT26-0002", "B.Tech Computer Science & Engineering",
                "Northstar Institute of Technology",
                "Official academic standing & semester enrollment verification.",
                "Dr. Nandini Kulkarni", now.AddDays(-2), now.AddYears(1));

            var srvReq2 = StudentServiceRequest.Create(nsId, "SRV-2026-0002", academics.Maya.Id, core.StudentMayaUser.Id, "Maya Lin", StudentServiceType.NoDuesClearance, bonChain.Id, "Annual scholarship renewal clearance", "Library & lab clearance requested.", null, null, null, 2, now.AddDays(-1));
            srvReq2.AddApprovalStep(1, "Advisor Verification", "Faculty", "Department Office");
            srvReq2.AddApprovalStep(2, "Registrar Sign-Off", "Principal", "Academic Registrar");

            dbContext.ServiceApprovalAuditLogs.AddRange(log1, log2);
            dbContext.VerifiableStudentCertificates.AddRange(cert1, cert2);
            dbContext.StudentServiceRequests.AddRange(srvReq1, srvReq2);

            var grievance1 = StudentGrievance.Create(nsId, "GRV-2026-001", academics.Sofia.Id, core.StudentAaravUser.Id, false, GrievanceCategory.Infrastructure, GrievancePriority.Medium, "West Wing Shuttle Wi-Fi Dropouts", "Onboard Wi-Fi drops near Highway 101 exit during morning route.", now.AddDays(-4));
            grievance1.UpdateStatus(GrievanceStatus.UnderInvestigation, "Transport Operations", false, "Router firmware update scheduled this weekend.", "Dr. Vikram Deshmukh", now.AddDays(-2));
            dbContext.StudentGrievances.Add(grievance1);

            var ticket1 = HelpdeskTicket.Create(nsId, "HD-2026-001", academics.Aarav.Id, core.StudentAaravUser.Id, "Aarav Sharma", HelpdeskTicketCategory.PortalAccess, GrievancePriority.Medium, "MFA Authenticator Sync Check", "Verified backup recovery codes on new mobile device.", now.AddDays(-5));
            ticket1.AddComment(core.NorthstarAdmin.Id, "IT Helpdesk", "College Owner", false, "Backup MFA sync verified cleanly.", now.AddDays(-4));
            ticket1.UpdateStatus(HelpdeskTicketStatus.Resolved, "Campus IT Desk", "User confirmed MFA access works across devices.", now.AddDays(-4));
            var ticket2 = HelpdeskTicket.Create(nsId, "HD-2026-002", academics.Maya.Id, core.StudentMayaUser.Id, "Maya Lin", HelpdeskTicketCategory.IdCard, GrievancePriority.Low, "Smart RFID Badge Replacement", "Requesting duplicate smart ID badge for Ada Robotics Lab entry.", now.AddDays(-1));
            dbContext.HelpdeskTickets.AddRange(ticket1, ticket2);

            // 3. Reporting & Analytics (Phase 16) — generate REAL PDF & Excel files via IReportDocumentGenerator!
            var feeReportData = new ReportDataResultDto(
                ReportCategory.FeeCollection,
                "Fall 2026 Fee Collection Summary",
                "Verified tuition collections and invoice balances for Northstar Institute of Technology",
                "Academic Year: AY-2026-27",
                now,
                3,
                [
                    new ReportKpiDto("Total Billed", "$17,500.00", "3 invoices", "primary"),
                    new ReportKpiDto("Net Collected", "$9,000.00", "2 verified payments", "success"),
                    new ReportKpiDto("Outstanding Balance", "$8,500.00", "Pending & partial", "warn")
                ],
                [
                    new ReportChartPointDto("Aarav Sharma", 6000m, "Paid", "Student", "NSIT26-0001", "#10b981"),
                    new ReportChartPointDto("Maya Lin", 3000m, "Partial", "Student", "NSIT26-0002", "#3b82f6"),
                    new ReportChartPointDto("Sofia Alvarez", 0m, "Issued", "Student", "NSIT26-0003", "#f59e0b")
                ],
                [
                    new ReportChartPointDto("Collected", 9000m, null, null, null, "#10b981"),
                    new ReportChartPointDto("Outstanding", 8500m, null, null, null, "#f59e0b")
                ],
                ["Invoice #", "Student", "Status", "Grand Total", "Paid", "Balance"],
                [
                    ["INV-2026-0001", "Aarav Sharma", "Paid", "$6,000.00", "$6,000.00", "$0.00"],
                    ["INV-2026-0002", "Maya Lin", "PartiallyPaid", "$6,000.00", "$3,000.00", "$3,000.00"],
                    ["INV-2026-0003", "Sofia Alvarez", "Issued", "$5,500.00", "$0.00", "$5,500.00"]
                ]);

            var feePdfBytes = reportDocumentGenerator.GeneratePdf(feeReportData, core.Northstar.Name);
            var storedFeePdf = await SaveBytesAsync(nsId, "reports", "northstar-fee-collection-fall2026.pdf", "application/pdf", feePdfBytes, ct);
            var runPdf = ReportExecutionRecord.Create(nsId, "RPT-FIN-2026-001", feeReportData.Title, ReportCategory.FeeCollection, ReportExportFormat.Pdf, false, null, "{}", now.AddDays(-30), now, core.NorthstarAdmin.Id, core.NorthstarAdmin.Email!);
            runPdf.MarkCompleted(3, "{\"collected\":9000,\"outstanding\":8500}", storedFeePdf.StorageKey, storedFeePdf.FileName, storedFeePdf.ContentType, storedFeePdf.SizeBytes, now.AddHours(-3));

            var examReportData = new ReportDataResultDto(
                ReportCategory.ExaminationResults,
                "Fall 2026 Examination Results & SGPA Digest",
                "Published grade card analytics for B.Tech CSE Honors Cohort",
                "Cycle: EX-FALL26-END",
                now,
                3,
                [
                    new ReportKpiDto("Pass Rate", "100%", "3 of 3 passed", "success"),
                    new ReportKpiDto("Average SGPA", "8.90", "10-point scale", "primary")
                ],
                [
                    new ReportChartPointDto("Aarav Sharma", 9.50m, "SGPA", null, null, "#2563eb"),
                    new ReportChartPointDto("Maya Lin", 9.00m, "SGPA", null, null, "#0ea5e9"),
                    new ReportChartPointDto("Sofia Alvarez", 8.20m, "SGPA", null, null, "#10b981")
                ],
                [new ReportChartPointDto("Pass", 3m, null, null, null, "#10b981")],
                ["Grade Card #", "Student", "SGPA", "CGPA", "Percentage", "Outcome"],
                [
                    ["GC-FALL26-0001", "Aarav Sharma", "9.50", "9.25", "90.0%", "Pass"],
                    ["GC-FALL26-0002", "Maya Lin", "9.00", "8.90", "85.0%", "Pass"],
                    ["GC-FALL26-0003", "Sofia Alvarez", "8.20", "8.45", "79.0%", "Pass"]
                ]);

            var examExcelBytes = reportDocumentGenerator.GenerateExcel(examReportData, core.Northstar.Name);
            var storedExamExcel = await SaveBytesAsync(nsId, "reports", "northstar-exam-results-fall2026.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", examExcelBytes, ct);
            var runExcel = ReportExecutionRecord.Create(nsId, "RPT-EXM-2026-002", examReportData.Title, ReportCategory.ExaminationResults, ReportExportFormat.Excel, false, null, "{}", now.AddDays(-15), now, core.Principal.Id, core.Principal.Email!);
            runExcel.MarkCompleted(3, "{\"passRate\":100,\"avgSgpa\":8.9}", storedExamExcel.StorageKey, storedExamExcel.FileName, storedExamExcel.ContentType, storedExamExcel.SizeBytes, now.AddHours(-2));

            dbContext.ReportExecutions.AddRange(runPdf, runExcel);
            dbContext.ScheduledReports.AddRange(
                ScheduledReportDefinition.Create(nsId, "SCH-FEE-WEEKLY", "Weekly Tuition Collection Executive Digest", ReportCategory.FeeCollection, ReportExportFormat.Pdf, ReportScheduleFrequency.Weekly, "Every Monday 07:00 UTC", "{}", "admin@northstar.edu,principal@northstar.edu", now.AddDays(4), core.NorthstarAdmin.Email!),
                ScheduledReportDefinition.Create(nsId, "SCH-ATT-DAILY", "Daily Cohort Attendance Summary", ReportCategory.Attendance, ReportExportFormat.Excel, ReportScheduleFrequency.Daily, "Daily 18:00 UTC", "{}", "principal@northstar.edu", now.AddDays(1), core.Principal.Email!));

            // 4. College Website & CMS (Phase 17) — Northstar with Hero SVG + Real PNG Gallery + Real PDF Downloads!
            var nsSite = WebsiteSiteConfiguration.CreateDefault(nsId, core.Northstar.Name, core.Northstar.Slug, "#2563eb", "#0ea5e9", "#10b981");
            nsSite.Update(
                "Northstar Institute of Technology",
                "Innovating Distributed Intelligence, Robotics & Engineering Leadership",
                "Fall 2026 Admissions Open • NAAC A++ / ABET Accredited",
                "Build Tomorrow's Systems at Northstar Tech",
                "Multidisciplinary engineering, AI research labs, global placement partnerships, and a digital-first student experience across Silicon Valley.",
                "Apply for Admission",
                "/admissions/portal/northstar-tech",
                "Explore Courses",
                "#courses",
                "/demo/campus-hero-northstar.svg",
                "Founded in 1998 in San Jose, Northstar Institute of Technology unites foundational systems research with hands-on industry studios across two Silicon Valley campuses.",
                "To cultivate ethical engineers, systems architects, and scientific leaders shaping resilient global infrastructure.",
                "Deliver research-driven degree programs with small cohort mentorship, modern cleanroom labs, and transparent student outcomes.",
                "Welcome to an academic community where curiosity meets engineering rigor. Our Fall 2026 cohort brings scholars from 18 regions together.",
                "Dr. Nandini Kulkarni",
                "#2563eb", "#0ea5e9", "#10b981", "Inter",
                true, "Fall 2026 UG & Spring 2027 PG applications are open! Track your status online anytime.",
                "Official digital campus & admissions portal for Northstar Institute of Technology.",
                "1200 Discovery Way, San Jose, CA 95110, USA",
                "admissions@northstar.edu",
                "+1-415-555-0140",
                "[{\"platform\":\"LinkedIn\",\"url\":\"https://linkedin.com\"},{\"platform\":\"GitHub\",\"url\":\"https://github.com\"}]",
                "{page} • Northstar Tech",
                "Explore Northstar Institute of Technology departments, courses, faculty, admissions, campus gallery, placements, and prospectus downloads.",
                "Northstar Tech, Engineering College, AI Robotics, Computer Science Admissions",
                "/demo/campus-hero-northstar.svg",
                "http://localhost:4200/site/northstar-tech",
                true);
            nsSite.SetPublished(true, "admin@northstar.edu", now.AddDays(-10));
            dbContext.WebsiteSiteConfigurations.Add(nsSite);

            dbContext.WebsiteNavigationItems.AddRange(
                WebsiteNavigationItem.Create(nsId, WebsiteNavLocation.Header, "About", "about", false, false, 1, true, null),
                WebsiteNavigationItem.Create(nsId, WebsiteNavLocation.Header, "Academics", "academics", false, false, 2, true, null),
                WebsiteNavigationItem.Create(nsId, WebsiteNavLocation.Header, "Campus Life", "campus-life", false, false, 3, true, null),
                WebsiteNavigationItem.Create(nsId, WebsiteNavLocation.Footer, "Admissions Portal", "/admissions/portal/northstar-tech", false, false, 1, true, "Admissions"),
                WebsiteNavigationItem.Create(nsId, WebsiteNavLocation.Footer, "Verify Certificate", "/verify-certificate/NSIT-BON-2026-001", false, false, 2, true, "Verification"));

            var pgAbout = WebsitePage.Create(nsId, "about", "About Northstar Tech", "Two Silicon Valley campuses dedicated to systems engineering, AI, and leadership.", "## Our Heritage\nFounded in 1998, Northstar Institute of Technology serves over 4,500 scholars across **Main Innovation Campus** and **Ada Innovation Hub**.\n\n### Accreditation\n- NAAC A++ Institutional Grade\n- ABET Accredited Computing & Robotics Programs", "/demo/campus-hero-northstar.svg", "standard", 1, "About Northstar Tech", "Heritage, leadership, and accreditation.", "about,northstar,heritage");
            pgAbout.Publish("admin@northstar.edu", now.AddDays(-9));
            var pgAcad = WebsitePage.Create(nsId, "academics", "Academic Ecosystem & Research Labs", "Project-based engineering curricula backed by 10-point CGPA transparency.", "## Research Centers\n1. Distributed Cloud & Consensus Systems Lab\n2. Autonomous Robotics Cleanroom\n3. FinTech & Venture Strategy Studio", null, "standard", 2, "Academics at Northstar", "Programs, labs, and curriculum overview.", "academics,labs,courses");
            pgAcad.Publish("admin@northstar.edu", now.AddDays(-9));
            var pgLife = WebsitePage.Create(nsId, "campus-life", "Residential Campus & Student Life", "Aurora Scholars Residence, electric shuttle network, and 30+ engineering clubs.", "## Campus Experience\nStudents enjoy modern co-ed residence halls, 24x7 central library access during exams, and direct transit links across the Bay Area.", null, "standard", 3, "Campus Life", "Hostels, library, clubs, and transit.", "hostel,library,campus life");
            pgLife.Publish("admin@northstar.edu", now.AddDays(-9));
            dbContext.WebsitePages.AddRange(pgAbout, pgAcad, pgLife);

            var news1 = WebsiteContentItem.Create(nsId, WebsiteContentType.News, "northstar-ai-lab-grant-2026", "Northstar Awarded $4.2M Distributed AI Infrastructure Grant", "New GPU cluster and open-source consensus testbed launching in Ada Innovation Hub.", "The Department of Computer Science & Engineering, led by Dr. Elena Rostova and Prof. Marcus Chen, has secured multi-year funding to expand undergraduate research.", "Research", "/demo/campus-hero-northstar.svg", null, null, null, true, "AI Infrastructure Grant", "Distributed AI grant announcement.");
            news1.Publish("admin@northstar.edu", now.AddDays(-5));
            var event1 = WebsiteContentItem.Create(nsId, WebsiteContentType.Event, "fall-2026-hackathon-symposium", "Northstar Annual AI & Cloud Hackathon 2026", "36-hour engineering buildathon with mentors from Acme Cloud Systems and Helios AI Labs.", "Student teams build production prototypes across distributed databases, robotics telemetry, and EdTech.", "Hackathon", null, now.AddDays(12), now.AddDays(14), "Ada Innovation Hub Atrium", true, "AI & Cloud Hackathon 2026", "Annual campus engineering hackathon.");
            event1.Publish("admin@northstar.edu", now.AddDays(-3));
            var ann1 = WebsiteContentItem.Create(nsId, WebsiteContentType.Announcement, "merit-scholarship-window-2026", "Fall 2026 Merit Scholarship Applications Extended", "Top-decile applicants qualify for up to 50% tuition waiver on B.Tech & M.Tech cohorts.", "Submit verified transcripts before the Fall 2026 intake cutoff via the online admission portal.", "Scholarships", null, null, null, null, true, "Merit Scholarships 2026", "Scholarship extension notice.");
            ann1.Publish("admin@northstar.edu", now.AddDays(-2));
            dbContext.WebsiteContentItems.AddRange(news1, event1, ann1);

            // Real PNG Gallery Photos saved into ITenantFileStorageService
            var photo1Bytes = ProceduralPngGenerator.GenerateCampusPhotoPng("#0f172a", "#1d4ed8", "#1e293b", "#38bdf8");
            var storedPhoto1 = await SaveBytesAsync(nsId, "website-media", "turing-innovation-plaza.png", "image/png", photo1Bytes, ct);
            var photo2Bytes = ProceduralPngGenerator.GenerateCampusPhotoPng("#1e1b4b", "#0f766e", "#0f172a", "#34d399");
            var storedPhoto2 = await SaveBytesAsync(nsId, "website-media", "ada-robotics-wing.png", "image/png", photo2Bytes, ct);
            var photo3Bytes = ProceduralPngGenerator.GenerateCampusPhotoPng("#312e81", "#be185d", "#1e293b", "#fbbf24");
            var storedPhoto3 = await SaveBytesAsync(nsId, "website-media", "aurora-scholars-dusk.png", "image/png", photo3Bytes, ct);

            dbContext.WebsiteMediaItems.AddRange(
                WebsiteMediaItem.Create(nsId, WebsiteMediaType.Photo, "Turing Block & Central Plaza", "Glass atrium and smart lecture halls at Main Innovation Campus.", "Architecture", "Turing Block building at dusk", null, null, storedPhoto1.StorageKey, storedPhoto1.FileName, storedPhoto1.ContentType, storedPhoto1.SizeBytes, 1, true, true, now.AddDays(-7)),
                WebsiteMediaItem.Create(nsId, WebsiteMediaType.Photo, "Ada Innovation Hub — Robotics Wing", "Cleanroom embedded labs and autonomous systems courtyard.", "Research Labs", "Ada Innovation Hub exterior", null, null, storedPhoto2.StorageKey, storedPhoto2.FileName, storedPhoto2.ContentType, storedPhoto2.SizeBytes, 2, true, true, now.AddDays(-6)),
                WebsiteMediaItem.Create(nsId, WebsiteMediaType.Photo, "Aurora Scholars Residence Sunset", "Co-ed residential plaza and green quad at sunset.", "Campus Life", "Aurora Scholars residence at sunset", null, null, storedPhoto3.StorageKey, storedPhoto3.FileName, storedPhoto3.ContentType, storedPhoto3.SizeBytes, 3, false, true, now.AddDays(-5)),
                WebsiteMediaItem.Create(nsId, WebsiteMediaType.Video, "Virtual Campus Tour 2026", "Guided tour of labs, classrooms, library, and student lounges.", "Virtual Tour", "Campus tour video", "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerEscapes.mp4", "/demo/campus-hero-northstar.svg", null, null, "video/mp4", 0, 4, true, true, now.AddDays(-4)),
                WebsiteMediaItem.Create(nsId, WebsiteMediaType.Video, "Robotics Lab Demo Showcase", "Autonomous rover navigation trials by M.Tech ECE scholars.", "Research Labs", "Robotics lab showcase video", "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerJoy.mp4", "/demo/campus-hero-northstar.svg", null, null, "video/mp4", 0, 5, false, true, now.AddDays(-3)));

            // Real PDF Download Center documents
            var prospectusPdf = GenerateSimpleBrochurePdf(core.Northstar.Name, "Northstar Tech Academic Prospectus 2026–2027", [
                ["Program", "Department", "Duration", "Annual Intake", "Delivery"],
                ["B.Tech CSE", "Computer Science & Eng.", "4 Years", "180 Seats", "Full-Time"],
                ["M.Tech Robotics & AI", "Electronics & Robotics", "2 Years", "60 Seats", "Full-Time"],
                ["MBA FinTech Leadership", "Tech Management", "2 Years", "90 Seats", "Hybrid"]
            ], now);
            var storedProspectus = await SaveBytesAsync(nsId, "website-downloads", "northstar-prospectus-2026-27.pdf", "application/pdf", prospectusPdf, ct);

            var calendarPdf = GenerateSimpleBrochurePdf(core.Northstar.Name, "Academic Calendar 2026–2027 (Fall & Spring)", [
                ["Event", "Target Cohort", "Start Date", "End Date", "Status"],
                ["Fall 2026 Orientation", "All New Admits", "2026-08-17", "2026-08-19", "Published"],
                ["Mid-Semester Expo", "Undergraduate & PG", "2026-10-22", "2026-10-23", "Published"],
                ["End-Semester Finals", "All Active Cohorts", "2026-12-07", "2026-12-19", "Published"]
            ], now);
            var storedCal = await SaveBytesAsync(nsId, "website-downloads", "northstar-academic-calendar-2026-27.pdf", "application/pdf", calendarPdf, ct);

            var scholarshipPdf = GenerateSimpleBrochurePdf(core.Northstar.Name, "Merit Scholarship & Fee Policy Guide 2026", [
                ["Quota / Category", "Seats", "Min Qualification", "Tuition Waiver", "Notes"],
                ["Merit Honors", "80", "90%+", "Up to 50%", "Renewable yearly"],
                ["EWS Support Grant", "20", "70%+", "Up to 40%", "Income-verified"],
                ["International / NRI", "20", "70%+", "Up to 25%", "Global cohort"]
            ], now);
            var storedScholar = await SaveBytesAsync(nsId, "website-downloads", "northstar-scholarship-guide-2026.pdf", "application/pdf", scholarshipPdf, ct);

            dbContext.WebsiteDownloadItems.AddRange(
                WebsiteDownloadItem.Create(nsId, "2026–2027 Undergraduate & Postgraduate Prospectus", "Prospectus", "Complete curriculum guide, lab facilities, and admission roadmap.", storedProspectus.FileName, storedProspectus.ContentType, storedProspectus.SizeBytes, storedProspectus.StorageKey, null, 1, true, now.AddDays(-8)),
                WebsiteDownloadItem.Create(nsId, "Official Academic Calendar 2026–2027", "Academic Calendar", "Semester dates, holidays, and examination schedules.", storedCal.FileName, storedCal.ContentType, storedCal.SizeBytes, storedCal.StorageKey, null, 2, true, now.AddDays(-7)),
                WebsiteDownloadItem.Create(nsId, "Merit Scholarships & Tuition Fee Policy", "Scholarships & Forms", "Eligibility rules for merit waivers and financial aid.", storedScholar.FileName, storedScholar.ContentType, storedScholar.SizeBytes, storedScholar.StorageKey, null, 3, true, now.AddDays(-6)));

            dbContext.WebsiteContactSubmissions.AddRange(
                WebsiteContactSubmission.Create(nsId, "Jordan Alvarez", "jordan.alvarez@example.org", "+1-408-555-0133", "Campus Visit Request for Fall 2026 CSE", "Computer Science & Engineering", "Would love to tour Turing Block and Ada Innovation Hub next Friday.", "127.0.0.1"),
                WebsiteContactSubmission.Create(nsId, "Meera Krishnan", "meera.k@example.org", "+1-650-555-0194", "Transfer Credit Inquiry", "Electronics & Robotics Engineering", "Checking credit transfer equivalence for M.Tech Robotics.", "127.0.0.1"));

            // 5. Advanced SaaS Platform (Phase 18) for Northstar
            var nsSub = await dbContext.CollegeSubscriptions.FirstAsync(s => s.TenantId == nsId, ct);

            var invPaid1 = SubscriptionInvoice.Create(nsId, "SUB-INV-2026-001", nsSub.Id, enterprisePlan.Id, enterprisePlan.Name, BillingCycle.Annual, SubscriptionInvoiceType.Initial, 11990m, 0m, 0m, "USD", now.AddMonths(-6), now.AddMonths(6), now.AddMonths(-6), now.AddMonths(-6).AddDays(15), "[{\"item\":\"Enterprise University Suite Annual\",\"amount\":11990}]");
            invPaid1.MarkPaid("STRIPE-CH-998120", now.AddMonths(-6).AddDays(2));
            var invPaid2 = SubscriptionInvoice.Create(nsId, "SUB-INV-2026-002", nsSub.Id, enterprisePlan.Id, enterprisePlan.Name, BillingCycle.Monthly, SubscriptionInvoiceType.Manual, 299m, 0m, 0m, "USD", now.AddMonths(-1), now, now.AddMonths(-1), now.AddMonths(-1).AddDays(15), "[{\"item\":\"Dedicated OIDC SSO & Custom Domain Add-on\",\"amount\":299}]");
            invPaid2.MarkPaid("STRIPE-CH-998410", now.AddMonths(-1).AddDays(1));
            var invOpen = SubscriptionInvoice.Create(nsId, "SUB-INV-2026-003", nsSub.Id, enterprisePlan.Id, enterprisePlan.Name, BillingCycle.Annual, SubscriptionInvoiceType.Renewal, 11990m, 0m, 0m, "USD", now.AddMonths(6), now.AddMonths(18), now.AddDays(-2), now.AddDays(28), "[{\"item\":\"Enterprise University Suite Renewal\",\"amount\":11990}]");
            dbContext.SubscriptionInvoices.AddRange(invPaid1, invPaid2, invOpen);

            var periodKey = $"{now:yyyy-MM}";
            dbContext.TenantUsageMetrics.AddRange(
                TenantUsageMetricRecord.Create(nsId, UsageMetricType.ApiCalls, periodKey, 18420, "requests", "telemetry-worker", now),
                TenantUsageMetricRecord.Create(nsId, UsageMetricType.ReportExports, periodKey, 24, "exports", "reporting-engine", now),
                TenantUsageMetricRecord.Create(nsId, UsageMetricType.ActiveStudents, periodKey, 3, "students", "sis-sync", now));

            var t1 = TenantOnboardingTask.Create(nsId, "PROFILE_VERIFIED", "Verify College Profile & Accreditation", "Confirm institution details and primary contact.", 1);
            t1.MarkCompleted(now.AddDays(-18), "Verified");
            var t2 = TenantOnboardingTask.Create(nsId, "BRANDING_LOGO", "Upload Institutional Crest Logo", "Upload PNG logo and configure brand palette.", 2);
            t2.MarkCompleted(now.AddDays(-18), "PNG crest uploaded");
            var t3 = TenantOnboardingTask.Create(nsId, "ADMIN_ASSIGNED", "Assign College Owner & Principal", "Configure IAM accounts and MFA.", 3);
            t3.MarkCompleted(now.AddDays(-17), "Owner & Principal active");
            var t4 = TenantOnboardingTask.Create(nsId, "ACADEMICS_READY", "Setup Departments & Academic Calendar", "Create initial departments, semesters, and courses.", 4);
            t4.MarkCompleted(now.AddDays(-15), "3 departments active");
            var t5 = TenantOnboardingTask.Create(nsId, "WEBSITE_PUBLISHED", "Publish Public College Website", "Activate public website & admission portal.", 5);
            t5.MarkCompleted(now.AddDays(-10), "Site live at /site/northstar-tech");
            dbContext.TenantOnboardingTasks.AddRange(t1, t2, t3, t4, t5);

            var dom1 = TenantCustomDomain.Create(nsId, "erp.northstar.edu", "DNS_TXT", "nsit-verify-9910a8b2", true);
            dom1.MarkVerifiedAndActivateSsl(now.AddDays(-12));
            var dom2 = TenantCustomDomain.Create(nsId, "admissions.northstar.edu", "DNS_TXT", "nsit-verify-3341c7d9", false);
            dbContext.TenantCustomDomains.AddRange(dom1, dom2);

            var wl = TenantWhiteLabelProfile.CreateDefault(nsId, core.Northstar.Name);
            wl.Update("Northstar Digital Campus", "Northstar Tech ERP & Student Portal", "/demo/campus-hero-northstar.svg", null, true, "Northstar Admissions & Registrar", "http://localhost:4200/site/northstar-tech", null, null, "{\"--brand-accent\":\"#2563eb\"}");
            dbContext.TenantWhiteLabelProfiles.Add(wl);

            var int1 = TenantIntegrationConfig.Create(nsId, "azure-ad-oidc", "Identity SSO", "Microsoft Entra ID OIDC", true, "https://login.microsoftonline.com/common/v2.0", "{\"tenant\":\"northstar.edu\"}", null, "demo-configured");
            int1.MarkVerified(now.AddDays(-10));
            var int2 = TenantIntegrationConfig.Create(nsId, "stripe-hosted", "Payments", "Hosted Tuition Checkout", true, "https://api.stripe.com/v1", "{\"currency\":\"USD\"}", null, "demo-configured");
            int2.MarkVerified(now.AddDays(-8));
            dbContext.TenantIntegrationConfigs.AddRange(int1, int2);

            var wh1 = TenantWebhookSubscription.Create(nsId, "Admissions SIS Sync", "https://hooks.northstar.edu/sis-sync", "admission.enrolled,student.created", HashSha256Hex("demo-whsec-northstar-1"), "whsec_demo1", true, 3);
            wh1.RecordDeliveryOutcome(true, now.AddHours(-5));
            var wh2 = TenantWebhookSubscription.Create(nsId, "Finance ERP Ledger Feed", "https://hooks.northstar.edu/ledger", "finance.payment.verified,invoice.issued", HashSha256Hex("demo-whsec-northstar-2"), "whsec_demo2", true, 3);
            wh2.RecordDeliveryOutcome(true, now.AddHours(-3));
            dbContext.TenantWebhookSubscriptions.AddRange(wh1, wh2);

            dbContext.TenantWebhookDeliveryLogs.AddRange(
                TenantWebhookDeliveryLog.Create(nsId, wh1.Id, "admission.enrolled", "{\"studentId\":\"NSIT26-0001\"}", "t=1797500000,v1=demo", 200, "{\"ok\":true}", true, 1, 42, now.AddHours(-5)),
                TenantWebhookDeliveryLog.Create(nsId, wh2.Id, "finance.payment.verified", "{\"paymentNumber\":\"PAY-2026-0001\"}", "t=1797505000,v1=demo", 200, "{\"ok\":true}", true, 1, 38, now.AddHours(-3)));

            dbContext.TenantApiKeys.AddRange(
                TenantApiKey.Create(nsId, "SIS Read-Only Sync Key", "cerp_live_ns01", HashSha256Hex("demo-apikey-northstar-sis"), "students:read,admissions:read", 240, now.AddYears(1)),
                TenantApiKey.Create(nsId, "BI Analytics Export Key", "cerp_live_ns02", HashSha256Hex("demo-apikey-northstar-bi"), "reports:read,finance:read", 120, now.AddYears(1)));

            var st1 = SaasSupportTicket.Create(nsId, "SUP-2026-001", "Configure custom TLS certificate on erp.northstar.edu", SaasTicketCategory.CustomDomain, SaasTicketPriority.High, "admin@northstar.edu", now.AddDays(-6));
            st1.RecordStaffReply(now.AddDays(-5));
            st1.UpdateStatus(SaasTicketStatus.Resolved, "superadmin@collegeerp.local", now.AddDays(-4));
            var st2 = SaasSupportTicket.Create(nsId, "SUP-2026-002", "Request bulk alumni transcript export format guidance", SaasTicketCategory.DataExport, SaasTicketPriority.Normal, "principal@northstar.edu", now.AddDays(-1));
            dbContext.SaasSupportTickets.AddRange(st1, st2);
            dbContext.SaasSupportTicketMessages.AddRange(
                SaasSupportTicketMessage.Create(nsId, st1.Id, "admin@northstar.edu", "College Owner", "DNS TXT record added for erp.northstar.edu.", false),
                SaasSupportTicketMessage.Create(nsId, st1.Id, "superadmin@collegeerp.local", "Platform Super Admin", "DNS verified and managed TLS certificate provisioned.", false));

            await dbContext.SaveChangesAsync(ct);
        }

        // Crestview Secondary Public College Website (Phase 17)
        using (tenantExecutionScope.BeginTenantScope(cvId))
        {
            var cvSite = WebsiteSiteConfiguration.CreateDefault(cvId, core.Crestview.Name, core.Crestview.Slug, "#7c3aed", "#0f766e", "#f59e0b");
            cvSite.Update(
                "Crestview College of Arts & Sciences",
                "Humanities, Global Economics & Interdisciplinary Honors",
                "Accredited Liberal Arts & Policy Institution",
                "Think Critically, Lead Globally at Crestview",
                "Honors seminars in World Literature, Quantitative Economics, and Cultural Policy on Heritage Hill Campus.",
                "Apply to Crestview",
                "/admissions/portal/crestview-arts",
                "Explore Programs",
                "#courses",
                "/demo/campus-hero-crestview.svg",
                "Established in 1964 in Cambridge, Crestview blends seminar-style humanities with quantitative social science.",
                "To inspire humane scholarship and rigorous policy inquiry.",
                "Mentor undergraduate thinkers through small seminar instruction and civic partnerships.",
                "We welcome intellectually curious scholars to Heritage Hill.",
                "Prof. Claire Bennett",
                "#7c3aed", "#0f766e", "#f59e0b", "Inter",
                false, null,
                "Official portal for Crestview College of Arts & Sciences.",
                "88 Harvard Square, Cambridge, MA 02138, USA",
                "admissions@crestview.edu",
                "+1-617-555-0188",
                "[]",
                "{page} • Crestview Arts",
                "Explore humanities and economics programs at Crestview College.",
                "Crestview College, Liberal Arts, Economics, Literature",
                "/demo/campus-hero-crestview.svg",
                "http://localhost:4200/site/crestview-arts",
                true);
            cvSite.SetPublished(true, "admin@crestview.edu", now.AddDays(-8));
            dbContext.WebsiteSiteConfigurations.Add(cvSite);

            var cvAbout = WebsitePage.Create(cvId, "about", "Heritage Hill Campus", "Over six decades of liberal arts scholarship in Cambridge.", "## Heritage & Seminars\nSmall faculty-to-student seminar ratios encourage deep inquiry.", "/demo/campus-hero-crestview.svg", "standard", 1, null, null, null);
            cvAbout.Publish("admin@crestview.edu", now.AddDays(-8));
            var cvNews = WebsiteContentItem.Create(cvId, WebsiteContentType.News, "crestview-policy-fellowship-2026", "Crestview Launches 2026 Economic Policy Fellowship", "Undergraduate fellows partner with New England civic institutes.", "Twelve second-year economics students awarded summer research stipends.", "Fellowships", null, null, null, null, true, null, null);
            cvNews.Publish("admin@crestview.edu", now.AddDays(-4));

            var cvPhotoBytes = ProceduralPngGenerator.GenerateCampusPhotoPng("#1e1b4b", "#7c3aed", "#1e293b", "#fbbf24");
            var storedCvPhoto = await SaveBytesAsync(cvId, "website-media", "heritage-clocktower.png", "image/png", cvPhotoBytes, ct);
            dbContext.WebsitePages.Add(cvAbout);
            dbContext.WebsiteContentItems.Add(cvNews);
            dbContext.WebsiteMediaItems.Add(WebsiteMediaItem.Create(cvId, WebsiteMediaType.Photo, "Heritage Clocktower Quad", "Historic main hall and seminar courtyard.", "Campus Heritage", "Heritage Clocktower Quad", null, null, storedCvPhoto.StorageKey, storedCvPhoto.FileName, storedCvPhoto.ContentType, storedCvPhoto.SizeBytes, 1, true, true, now.AddDays(-7)));

            // Crestview usage metric & onboarding sample
            dbContext.TenantUsageMetrics.Add(TenantUsageMetricRecord.Create(cvId, UsageMetricType.ApiCalls, $"{now:yyyy-MM}", 4120, "requests", "telemetry-worker", now));
            await dbContext.SaveChangesAsync(ct);
        }

        // Platform-wide Phase 18 SaaS Announcements, Feature Flags, Maintenance Config (disabled by default)
        using (tenantExecutionScope.BeginPlatformScope())
        {
            if (!await dbContext.PlatformAnnouncements.AnyAsync(ct))
            {
                dbContext.PlatformAnnouncements.AddRange(
                    PlatformAnnouncement.Create("CollegeERP Platform 2026.12 Live", "All 18 ERP modules including Public College Websites, Reporting Engine, and Advanced SaaS Metering are active.", AnnouncementSeverity.Release, null, now.AddDays(-5), now.AddDays(45), true, true, "Explore Reporting", "/reports"),
                    PlatformAnnouncement.Create("Enterprise Custom Domain Auto-SSL Enabled", "Verified custom tenant domains now automatically receive managed TLS provisioning.", AnnouncementSeverity.Info, "ENTERPRISE", now.AddDays(-2), now.AddDays(30), true, true, "Manage Domains", "/saas/tenant"));
            }

            if (!await dbContext.PlatformFeatureFlags.AnyAsync(ct))
            {
                dbContext.PlatformFeatureFlags.AddRange(
                    PlatformFeatureFlag.Create("public_college_website_v2", "Public College Website CMS v2", "Animated institutional showcase with gallery and download center.", "Website", true, 100, "STARTER,GROWTH,ENTERPRISE", null, null),
                    PlatformFeatureFlag.Create("ai_merit_insights", "Admission Merit Analytics Preview", "Automated merit distribution charts for admissions teams.", "Admissions", true, 100, "GROWTH,ENTERPRISE", null, null),
                    PlatformFeatureFlag.Create("custom_white_label_css", "White-Label Portal CSS Tokens", "Allows enterprise universities to inject custom portal tokens.", "SaaS", true, 100, "ENTERPRISE", null, null));
            }

            if (!await dbContext.PlatformMaintenanceConfigurations.AnyAsync(ct))
            {
                dbContext.PlatformMaintenanceConfigurations.Add(PlatformMaintenanceConfiguration.CreateDefault());
            }

            // Ensure Horizon usage metrics are initialized too
            dbContext.TenantUsageMetrics.Add(TenantUsageMetricRecord.Create(core.Horizon.Id, UsageMetricType.ApiCalls, $"{now:yyyy-MM}", 890, "requests", "telemetry-worker", now));
            await dbContext.SaveChangesAsync(ct);
        }
    }

    private async Task<StoredTenantFile> SaveBytesAsync(
        Guid tenantId,
        string category,
        string fileName,
        string contentType,
        byte[] bytes,
        CancellationToken ct)
    {
        using var stream = new MemoryStream(bytes);
        return await fileStorageService.SaveAsync(tenantId, category, fileName, contentType, stream, ct);
    }

    private byte[] GenerateSimpleBrochurePdf(
        string collegeName,
        string title,
        IReadOnlyList<IReadOnlyList<string>> rows,
        DateTimeOffset now)
    {
        var headers = rows[0];
        var bodyRows = rows.Skip(1).ToList();
        var data = new ReportDataResultDto(
            ReportCategory.Admissions,
            title,
            $"Official Publication — {collegeName}",
            "Published Demo Document",
            now,
            bodyRows.Count,
            [new ReportKpiDto("Document Status", "Official", "2026–2027", "primary")],
            [],
            [],
            headers,
            bodyRows);

        return reportDocumentGenerator.GeneratePdf(data, collegeName);
    }
}
