namespace CollegeERP.Domain.Identity;

public sealed record PermissionDefinition(
    string Code,
    string Module,
    string Name,
    string Description,
    RoleScope Scope);

public static class Permissions
{
    public static class Users
    {
        public const string Read = "users.read";
        public const string Invite = "users.invite";
        public const string Update = "users.update";
        public const string ManageStatus = "users.manage_status";
        public const string ManageRoles = "users.manage_roles";
    }

    public static class Roles
    {
        public const string Read = "roles.read";
        public const string Create = "roles.create";
        public const string Update = "roles.update";
        public const string Delete = "roles.delete";
        public const string AssignPermissions = "roles.assign_permissions";
    }

    public static class Sessions
    {
        public const string ReadOwn = "sessions.read_own";
        public const string RevokeOwn = "sessions.revoke_own";
        public const string ManageAll = "sessions.manage_all";
    }

    public static class Security
    {
        public const string AuditRead = "security.audit.read";
        public const string LoginHistoryRead = "security.login_history.read";
        public const string SettingsManage = "security.settings.manage";
    }

    public static class System
    {
        public const string StatusRead = "system.status.read";
        public const string DiagnosticsRun = "system.diagnostics.run";
    }

    public static class Colleges
    {
        public const string Read = "colleges.read";
        public const string Create = "colleges.create";
        public const string Approve = "colleges.approve";
        public const string ManageStatus = "colleges.manage_status";
        public const string AssignAdmin = "colleges.assign_admin";
    }

    public static class Subscriptions
    {
        public const string Read = "subscriptions.read";
        public const string Manage = "subscriptions.manage";
    }

    public static class Tenant
    {
        public const string ProfileRead = "tenant.profile.read";
        public const string ProfileManage = "tenant.profile.manage";
        public const string SettingsManage = "tenant.settings.manage";
        public const string ExportManage = "tenant.export.manage";
    }

    public static class Administration
    {
        public const string StructureRead = "admin.structure.read";
        public const string StructureManage = "admin.structure.manage";
        public const string FacilitiesRead = "admin.facilities.read";
        public const string FacilitiesManage = "admin.facilities.manage";
        public const string CalendarRead = "admin.calendar.read";
        public const string CalendarManage = "admin.calendar.manage";
        public const string CommunicationsRead = "admin.communications.read";
        public const string CommunicationsManage = "admin.communications.manage";
    }

    public static class Admissions
    {
        public const string Read = "admissions.read";
        public const string Manage = "admissions.manage";
        public const string Review = "admissions.review";
        public const string Enroll = "admissions.enroll";
    }

    public static class Students
    {
        public const string Read = "students.read";
        public const string Manage = "students.manage";
        public const string Lifecycle = "students.lifecycle";
        public const string Portal = "students.portal";
    }

    public static class Faculty
    {
        public const string Read = "faculty.read";
        public const string Manage = "faculty.manage";
        public const string Approvals = "faculty.approvals";
        public const string Portal = "faculty.portal";
    }

    public static class Timetable
    {
        public const string Read = "timetable.read";
        public const string Manage = "timetable.manage";
        public const string Publish = "timetable.publish";
    }

    public static class Attendance
    {
        public const string Read = "attendance.read";
        public const string Mark = "attendance.mark";
        public const string Approve = "attendance.approve";
        public const string Self = "attendance.self";
    }

    public static class Exams
    {
        public const string Read = "exams.read";
        public const string Manage = "exams.manage";
        public const string Marks = "exams.marks";
        public const string Approve = "exams.approve";
        public const string Self = "exams.self";
    }

    public static class Finance
    {
        public const string Read = "finance.read";
        public const string Manage = "finance.manage";
        public const string Collect = "finance.collect";
        public const string Approve = "finance.approve";
        public const string Self = "finance.self";
    }

    public static class Lms
    {
        public const string Read = "lms.read";
        public const string Manage = "lms.manage";
        public const string Grade = "lms.grade";
        public const string Learn = "lms.learn";
    }

    public static class Campus
    {
        public const string LibraryRead = "campus.library.read";
        public const string LibraryManage = "campus.library.manage";
        public const string HostelRead = "campus.hostel.read";
        public const string HostelManage = "campus.hostel.manage";
        public const string TransportRead = "campus.transport.read";
        public const string TransportManage = "campus.transport.manage";
        public const string Self = "campus.self";
    }

    public static class Hr
    {
        public const string Read = "hr.read";
        public const string Manage = "hr.manage";
        public const string Approve = "hr.approve";
        public const string Self = "hr.self";
    }

    public static class Placement
    {
        public const string Read = "placement.read";
        public const string Manage = "placement.manage";
        public const string Self = "placement.self";
    }

    public static class Notifications
    {
        public const string Read = "notifications.read";
        public const string Manage = "notifications.manage";
        public const string Self = "notifications.self";
    }

    public static class ParentPortal
    {
        public const string Portal = "parent.portal";
        public const string Manage = "parent.manage";
    }

    public static class StudentServices
    {
        public const string Read = "services.read";
        public const string Manage = "services.manage";
        public const string Approve = "services.approve";
        public const string Self = "services.self";
    }

    public static class Reporting
    {
        public const string Read = "reporting.read";
        public const string Export = "reporting.export";
        public const string Schedule = "reporting.schedule";
    }

    public static class Website
    {
        public const string Read = "website.read";
        public const string Manage = "website.manage";
        public const string Publish = "website.publish";
    }

    public static class SaasPlatform
    {
        public const string PlatformManage = "saas.platform.manage";
        public const string SupportManage = "saas.support.manage";
        public const string BillingManage = "saas.billing.manage";
        public const string DeveloperManage = "saas.developer.manage";
    }

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        new(Users.Read, "Users", "View Users", "View user directory, details, and pending invitations.", RoleScope.Tenant),
        new(Users.Invite, "Users", "Invite Users", "Send registration invitations and revoke pending invites.", RoleScope.Tenant),
        new(Users.Update, "Users", "Update Users", "Edit user profile attributes and status flags.", RoleScope.Tenant),
        new(Users.ManageStatus, "Users", "Lock / Unlock Users", "Lock, unlock, and activate/deactivate user accounts.", RoleScope.Tenant),
        new(Users.ManageRoles, "Users", "Assign User Roles", "Assign or remove roles on user accounts.", RoleScope.Tenant),

        new(Roles.Read, "Roles", "View Roles", "View built-in and custom roles and permission matrices.", RoleScope.Tenant),
        new(Roles.Create, "Roles", "Create Custom Roles", "Create new tenant-scoped or platform roles.", RoleScope.Tenant),
        new(Roles.Update, "Roles", "Update Custom Roles", "Rename or update custom role descriptions.", RoleScope.Tenant),
        new(Roles.Delete, "Roles", "Delete Custom Roles", "Remove unused custom roles.", RoleScope.Tenant),
        new(Roles.AssignPermissions, "Roles", "Assign Permissions", "Modify permissions granted to roles.", RoleScope.Tenant),

        new(Sessions.ReadOwn, "Sessions", "View Own Sessions", "Inspect active devices and sessions on own account.", RoleScope.Tenant),
        new(Sessions.RevokeOwn, "Sessions", "Revoke Own Sessions", "Sign out or revoke active sessions on own account.", RoleScope.Tenant),
        new(Sessions.ManageAll, "Sessions", "Manage User Sessions", "Inspect and revoke active sessions across users.", RoleScope.Tenant),

        new(Security.AuditRead, "Security", "View Security Audit Logs", "Inspect immutable security and IAM audit logs.", RoleScope.Tenant),
        new(Security.LoginHistoryRead, "Security", "View Login History", "Inspect authentication attempts and suspicious login flags.", RoleScope.Tenant),
        new(Security.SettingsManage, "Security", "Manage Security Settings", "Configure platform-wide security policies and defaults.", RoleScope.Platform),

        new(System.StatusRead, "System", "View System Status", "View platform health, module registry, and telemetry.", RoleScope.Platform),
        new(System.DiagnosticsRun, "System", "Run System Diagnostics", "Execute system validation probes and diagnostics.", RoleScope.Platform),

        new(Colleges.Read, "Colleges", "View Colleges", "View college directory, onboarding status, campuses, and SaaS KPIs.", RoleScope.Platform),
        new(Colleges.Create, "Colleges", "Create / Onboard Colleges", "Create college tenants and manage SaaS onboarding.", RoleScope.Platform),
        new(Colleges.Approve, "Colleges", "Approve / Reject Colleges", "Approve or reject pending college registrations.", RoleScope.Platform),
        new(Colleges.ManageStatus, "Colleges", "Manage College Status", "Activate, deactivate, suspend, and resume college tenants.", RoleScope.Platform),
        new(Colleges.AssignAdmin, "Colleges", "Assign College Admins", "Assign or invite primary owners and admins for colleges.", RoleScope.Platform),

        new(Subscriptions.Read, "Subscriptions", "View Subscriptions", "View SaaS subscription plans, usage limits, and billing status.", RoleScope.Platform),
        new(Subscriptions.Manage, "Subscriptions", "Manage Subscriptions & Features", "Create/edit SaaS plans, manage lifecycles, and override tenant features.", RoleScope.Platform),

        new(Tenant.ProfileRead, "Tenant", "View College Workspace", "View own college profile, campuses, branding, academic config, and usage.", RoleScope.Tenant),
        new(Tenant.ProfileManage, "Tenant", "Manage College Profile & Campuses", "Update own college profile, contact, branding, logo, academic config, and campuses.", RoleScope.Tenant),
        new(Tenant.SettingsManage, "Tenant", "Manage College Settings", "Manage college-specific operational and academic settings.", RoleScope.Tenant),
        new(Tenant.ExportManage, "Tenant", "Export College Data", "Request and download tenant-isolated data export archives.", RoleScope.Tenant),

        new(Administration.StructureRead, "Administration", "View Academic Structure", "View departments, programs, courses, branches, subjects, and sections.", RoleScope.Tenant),
        new(Administration.StructureManage, "Administration", "Manage Academic Structure", "Create, update, bulk import, and delete departments, programs, courses, branches, subjects, and sections.", RoleScope.Tenant),
        new(Administration.FacilitiesRead, "Administration", "View Facilities", "View college campuses, buildings, and classrooms.", RoleScope.Tenant),
        new(Administration.FacilitiesManage, "Administration", "Manage Facilities", "Create, update, bulk import, and delete buildings and classrooms.", RoleScope.Tenant),
        new(Administration.CalendarRead, "Administration", "View Academic Calendars", "View academic years, semesters, working days, holidays, and events.", RoleScope.Tenant),
        new(Administration.CalendarManage, "Administration", "Manage Academic Calendars", "Configure academic years, semesters, working days, holidays, and calendar events.", RoleScope.Tenant),
        new(Administration.CommunicationsRead, "Administration", "View Notices & Governance", "View college notices, document templates, and approval workflows.", RoleScope.Tenant),
        new(Administration.CommunicationsManage, "Administration", "Manage Notices & Governance", "Publish college notices and configure document templates and approval workflows.", RoleScope.Tenant),

        new(Admissions.Read, "Admissions", "View Admissions", "View admission cycles, applications, merit lists, reports, and seat allocations.", RoleScope.Tenant),
        new(Admissions.Manage, "Admissions", "Configure Admissions", "Manage admission cycles, dynamic forms, quota rules, entrance exams, and counseling sessions.", RoleScope.Tenant),
        new(Admissions.Review, "Admissions", "Review & Select Applicants", "Verify documents, evaluate eligibility, generate merit lists, allocate seats, approve/reject, and issue offer letters.", RoleScope.Tenant),
        new(Admissions.Enroll, "Admissions", "Confirm Admission Payments & Enrollment", "Record fee payments, confirm final enrollment, and generate Student IDs.", RoleScope.Tenant),

        new(Students.Read, "Students", "View Students & Records", "View student profiles, enrollment details, academic history, certificates, and requests.", RoleScope.Tenant),
        new(Students.Manage, "Students", "Manage Student Profiles & Academics", "Create/edit student profiles, guardians, documents, ID cards, course/semester registrations, fees, timetable, and portal items.", RoleScope.Tenant),
        new(Students.Lifecycle, "Students", "Manage Student Lifecycle", "Execute promotions, branch/college transfers, suspensions, withdrawals, alumni conversions, disciplinary actions, and certificate issuance.", RoleScope.Tenant),
        new(Students.Portal, "Students", "Access Student Portal", "Access personalized student portal dashboard, timetable, assignments, fees, library, hostel, transport, and support requests.", RoleScope.Tenant),

        new(Faculty.Read, "Faculty", "View Faculty & Reports", "View faculty profiles, qualifications, employment history, allocations, attendance, leaves, substitutions, performance records, and reports.", RoleScope.Tenant),
        new(Faculty.Manage, "Faculty", "Manage Faculty & Allocations", "Onboard faculty, manage profiles, qualifications, documents, department/subject/class allocations, timetable, announcements, attendance, and performance records.", RoleScope.Tenant),
        new(Faculty.Approvals, "Faculty", "Approve Leaves & Substitutions", "Approve or reject faculty leave requests and assign or update class substitutions.", RoleScope.Tenant),
        new(Faculty.Portal, "Faculty", "Access Faculty Portal", "Access faculty dashboard, today's classes, weekly timetable, assigned students, attendance entry, assignments, exam duties, marks entry, leaves, and calendar.", RoleScope.Tenant),

        new(Timetable.Read, "Timetable", "View Timetables & Room Schedules", "View master timetables, version history, change logs, room/lab allocations, faculty availability, and personal schedules.", RoleScope.Tenant),
        new(Timetable.Manage, "Timetable", "Manage Timetables & Substitutions", "Create/edit draft timetables, allocate faculty and rooms/labs, run conflict checks, configure faculty availability, and assign substitutions.", RoleScope.Tenant),
        new(Timetable.Publish, "Timetable", "Publish & Version Timetables", "Publish official timetables to students and faculty, archive schedules, and create new draft versions.", RoleScope.Tenant),

        new(Attendance.Read, "Attendance", "View Attendance & Analytics", "View attendance registers, analytics dashboards, calendars, shortage alerts, biometric logs, and export reports.", RoleScope.Tenant),
        new(Attendance.Mark, "Attendance", "Mark & Manage Attendance", "Mark manual/bulk/QR attendance, ingest biometric punches, dispatch parent notifications, and configure attendance rules.", RoleScope.Tenant),
        new(Attendance.Approve, "Attendance", "Approve Sessions & Corrections", "Approve/reject attendance sessions and review student/faculty attendance correction requests.", RoleScope.Tenant),
        new(Attendance.Self, "Attendance", "Self Attendance & Corrections", "Check in via QR attendance, inspect personal timetable and attendance calendar, and submit correction requests.", RoleScope.Tenant),

        new(Exams.Read, "Exams", "View Examinations & Analytics", "View exam configurations, cycles, schedules, seating, hall tickets, question papers, results, backlogs, and analytics.", RoleScope.Tenant),
        new(Exams.Manage, "Exams", "Manage Exams, Halls & Question Papers", "Configure grading systems, exam types, cycles, slots, hall & invigilator allocations, seating, hall tickets, and question banks/papers.", RoleScope.Tenant),
        new(Exams.Marks, "Exams", "Enter & Submit Exam Marks", "Enter internal, practical, and external assessment marks and manage supplementary registrations.", RoleScope.Tenant),
        new(Exams.Approve, "Exams", "Verify, Approve & Publish Results", "Verify and approve exam marks, publish versioned results, and review revaluation requests.", RoleScope.Tenant),
        new(Exams.Self, "Exams", "Student Hall Tickets, Transcripts & Revaluation", "Download own hall tickets, grade cards, cumulative transcripts, and submit revaluation requests.", RoleScope.Tenant),

        new(Finance.Read, "Finance", "View Finance, Invoices & Ledgers", "View fee structures, invoices, outstanding dues, ledgers, trial balance, receipts, and financial reports.", RoleScope.Tenant),
        new(Finance.Manage, "Finance", "Configure Fees, Taxes, Concessions & Ledgers", "Configure tax rules, course/semester fee structures, installment plans, concessions/scholarships, fee assignments, late fees, and manual ledger journals.", RoleScope.Tenant),
        new(Finance.Collect, "Finance", "Collect Payments, Send Reminders & Submit Refunds", "Record offline payments, submit refund requests, dispatch fee reminders, and execute payment reconciliation.", RoleScope.Tenant),
        new(Finance.Approve, "Finance", "Verify Payments & Approve Refunds", "Verify offline payments, approve/reject/process refunds, and void invoices.", RoleScope.Tenant),
        new(Finance.Self, "Finance", "Student Fee Invoices, Online Payment & Receipts", "View own invoices and installments, initiate online payments, download official receipts, and request refunds.", RoleScope.Tenant),

        new(Lms.Read, "LMS", "View Courses, Learners & Learning Analytics", "View LMS courses, modules, lesson materials, student progress, discussions, announcements, and learning analytics.", RoleScope.Tenant),
        new(Lms.Manage, "LMS", "Manage LMS Courses, Content & Access Controls", "Create/publish LMS courses, upload video/PDF materials, manage question banks, quizzes, cohorts, and enrollment access.", RoleScope.Tenant),
        new(Lms.Grade, "LMS", "Grade LMS Assignments, Quizzes & Feedback", "Grade student assignments and quizzes, endorse discussion replies, post faculty feedback, and issue certificates.", RoleScope.Tenant),
        new(Lms.Learn, "LMS", "Access LMS Learning Player & Assessments", "Enroll in courses, view video/PDF lessons, track progress, submit assignments, attempt quizzes, participate in discussions, and claim certificates.", RoleScope.Tenant),

        new(Campus.LibraryRead, "Campus Operations", "View Library Catalog, Copies & Circulation", "Search book catalog, ISBNs, barcode copies, active loans, reservations, and library reports.", RoleScope.Tenant),
        new(Campus.LibraryManage, "Campus Operations", "Manage Library Books, Issues, Returns & Fines", "Add books/copies with barcodes, issue, renew, return books, calculate late penalties, and export library reports.", RoleScope.Tenant),
        new(Campus.HostelRead, "Campus Operations", "View Hostel Buildings, Rooms, Beds & Logs", "Inspect hostel occupancy, resident allocations, visitor registers, gate movements, and hostel complaints.", RoleScope.Tenant),
        new(Campus.HostelManage, "Campus Operations", "Manage Hostel Rooms, Allocations, Visitors & Complaints", "Create hostel buildings/rooms/beds, allocate/checkout residents, log visitors & gate movements, resolve complaints, and export hostel reports.", RoleScope.Tenant),
        new(Campus.TransportRead, "Campus Operations", "View Fleet, Routes, Stops & Live GPS", "View vehicles, drivers, routes, stops, student transport passes, trip schedules, maintenance, and live GPS telemetry.", RoleScope.Tenant),
        new(Campus.TransportManage, "Campus Operations", "Manage Vehicles, Drivers, Routes, GPS & Trips", "Configure drivers, vehicles, routes/stops, assign student passes, log maintenance, schedule trips, ingest GPS pings, and export transport reports.", RoleScope.Tenant),
        new(Campus.Self, "Campus Operations", "Student Campus Services Self-Service", "Reserve library books, view own hostel room/transport pass details, and submit hostel complaints.", RoleScope.Tenant),

        new(Hr.Read, "HR & Payroll", "View Employees, Attendance, Payroll & Reports", "View employee directory, designations, attendance logs, leave balances, payroll runs, exit requests, and HR analytics.", RoleScope.Tenant),
        new(Hr.Manage, "HR & Payroll", "Manage HR, Statutory Rules & Payroll Runs", "Onboard employees, configure designations, leave policies, payroll structures, statutory rules, process payroll, and manage exits.", RoleScope.Tenant),
        new(Hr.Approve, "HR & Payroll", "Approve Leaves, Reimbursements & Payroll", "Approve employee leave requests, reimbursement claims, payroll runs, and exit clearances.", RoleScope.Tenant),
        new(Hr.Self, "HR & Payroll", "Employee Self-Service Portal", "Submit leave requests, reimbursement claims, upload personal HR documents, and view own payslips.", RoleScope.Tenant),

        new(Placement.Read, "Placement", "View Companies, Drives, Statistics & Alumni", "View registered companies, placement drives, selection pipelines, internships, alumni placements, and placement reports.", RoleScope.Tenant),
        new(Placement.Manage, "Placement", "Manage Drives, Interviews, Offers & Alumni", "Register companies and recruiters, configure drive eligibility, schedule interviews, advance applications, issue offer letters, and track internships/alumni.", RoleScope.Tenant),
        new(Placement.Self, "Placement", "Student Placement & Resume Portal", "Upload resumes, verify drive eligibility, submit placement applications, respond to offer letters, and view interview schedules.", RoleScope.Tenant),

        new(Notifications.Read, "Notifications", "View Delivery Logs, Templates & Dead Letters", "View tenant notification history, delivery metrics, templates, channel settings, and dead-letter queue.", RoleScope.Tenant),
        new(Notifications.Manage, "Notifications", "Dispatch, Configure Channels & Replay Dead Letters", "Configure notification templates, WhatsApp/SMS/Email/Push channels, schedule/bulk dispatch, replay dead letters, and manage automation jobs.", RoleScope.Tenant),
        new(Notifications.Self, "Notifications", "In-App Notification Center & Preferences", "Receive live notifications, manage own channel/event preferences, and mark notifications as read.", RoleScope.Tenant),

        new(ParentPortal.Portal, "Parent Portal", "Access Linked Student Parent Portal", "View linked student academics, attendance, results, fee dues, pay fees online, message faculty, and request meetings.", RoleScope.Tenant),
        new(ParentPortal.Manage, "Parent Portal", "Manage Parent Links & Communications", "Link parent accounts to students, respond to parent-faculty messages, and confirm parent meeting requests.", RoleScope.Tenant),

        new(StudentServices.Read, "Student Services", "View Service Requests, Certificates & Grievances", "Inspect student certificate requests, no-dues clearances, grievances, helpdesk tickets, and approval audit trails.", RoleScope.Tenant),
        new(StudentServices.Manage, "Student Services", "Configure Approval Chains, Certificates & Services", "Configure multi-step approval workflows, issue/revoke QR-verifiable certificates, verify documents, and manage helpdesk/grievances.", RoleScope.Tenant),
        new(StudentServices.Approve, "Student Services", "Decide Service Request Approval Steps", "Approve, reject, or return sequential workflow steps for Bonafide, Transfer, Migration, and No-Dues requests.", RoleScope.Tenant),
        new(StudentServices.Self, "Student Services", "Student Self-Service Requests, Grievances & Helpdesk", "Submit certificate, clearance, and document verification requests, track approval steps, log grievances, and open helpdesk tickets.", RoleScope.Tenant),

        new(Reporting.Read, "Reporting & Analytics", "View Analytics Dashboards, Reports & Downloads", "View role-based analytics dashboards, query all 13 ERP report modules, drill into charts, and inspect download audit logs.", RoleScope.Tenant),
        new(Reporting.Export, "Reporting & Analytics", "Generate & Download PDF/Excel Reports", "Execute synchronous and background report runs and export QuestPDF/ClosedXML/CSV binaries.", RoleScope.Tenant),
        new(Reporting.Schedule, "Reporting & Analytics", "Configure & Run Scheduled Reports", "Schedule recurring Daily/Weekly/Monthly reports and trigger background report queues.", RoleScope.Tenant),

        new(Website.Read, "Website & CMS", "View Website CMS, Pages & Inquiries", "View college website branding config, navigation menus, pages, news/events, media galleries, downloads, SEO sitemap, and contact inquiries.", RoleScope.Tenant),
        new(Website.Manage, "Website & CMS", "Manage Website Content, Media & Downloads", "Edit site branding, navigation, draft pages, news/events/announcements, photo/video galleries, download center items, and contact inquiry triage.", RoleScope.Tenant),
        new(Website.Publish, "Website & CMS", "Publish Website, Pages & Content", "Approve and publish or archive public college website pages, news/events, and live website availability.", RoleScope.Tenant),

        new(SaasPlatform.PlatformManage, "Advanced SaaS Platform", "Platform Governance, Feature Flags, Maintenance & Offboarding", "Manage platform maintenance mode, global announcements, feature flags, platform-wide audit dashboards, and tenant offboarding.", RoleScope.Platform),
        new(SaasPlatform.SupportManage, "Advanced SaaS Platform", "Manage Cross-Tenant SaaS Support Desk", "Respond to tenant support tickets, post internal engineering notes, assign staff, and update SLAs across colleges.", RoleScope.Platform),
        new(SaasPlatform.BillingManage, "Advanced SaaS Platform", "Manage Tenant Subscription Changes, Invoices, Domains & White-Label", "Upgrade/downgrade/renew subscriptions, pay invoices, view metering, run onboarding automation, and configure custom domains and white-label branding.", RoleScope.Tenant),
        new(SaasPlatform.DeveloperManage, "Advanced SaaS Platform", "Manage Tenant Integrations, Webhooks & API Keys", "Configure encrypted third-party integrations, HMAC outbound webhooks, and tenant API keys.", RoleScope.Tenant)
    ];

    public static IReadOnlyCollection<string> GetDefaultPermissionsForRole(string roleName)
    {
        return roleName switch
        {
            SystemRoles.PlatformSuperAdmin => All.Select(p => p.Code).ToArray(),
            SystemRoles.PlatformSupportAdmin =>
            [
                Users.Read,
                Roles.Read,
                Sessions.ReadOwn,
                Sessions.RevokeOwn,
                Security.AuditRead,
                Security.LoginHistoryRead,
                System.StatusRead,
                Colleges.Read,
                Subscriptions.Read,
                Administration.StructureRead,
                Administration.FacilitiesRead,
                Administration.CalendarRead,
                Administration.CommunicationsRead,
                Admissions.Read,
                Students.Read,
                Faculty.Read,
                Timetable.Read,
                Attendance.Read,
                Exams.Read,
                Finance.Read,
                Lms.Read,
                Campus.LibraryRead,
                Campus.HostelRead,
                Campus.TransportRead,
                Hr.Read,
                Placement.Read,
                Notifications.Read,
                Notifications.Self,
                StudentServices.Read,
                Reporting.Read,
                Reporting.Export,
                Website.Read,
                SaasPlatform.SupportManage
            ],
            SystemRoles.CollegeOwner => All
                .Where(p => p.Scope == RoleScope.Tenant)
                .Select(p => p.Code)
                .ToArray(),
            SystemRoles.CollegeAdmin =>
            [
                Users.Read, Users.Invite, Users.Update, Users.ManageStatus, Users.ManageRoles,
                Roles.Read, Roles.Create, Roles.Update, Roles.Delete, Roles.AssignPermissions,
                Sessions.ReadOwn, Sessions.RevokeOwn, Sessions.ManageAll,
                Security.AuditRead, Security.LoginHistoryRead,
                Tenant.ProfileRead, Tenant.ProfileManage, Tenant.SettingsManage, Tenant.ExportManage,
                Administration.StructureRead, Administration.StructureManage,
                Administration.FacilitiesRead, Administration.FacilitiesManage,
                Administration.CalendarRead, Administration.CalendarManage,
                Administration.CommunicationsRead, Administration.CommunicationsManage,
                Admissions.Read, Admissions.Manage, Admissions.Review, Admissions.Enroll,
                Students.Read, Students.Manage, Students.Lifecycle, Students.Portal,
                Faculty.Read, Faculty.Manage, Faculty.Approvals, Faculty.Portal,
                Timetable.Read, Timetable.Manage, Timetable.Publish,
                Attendance.Read, Attendance.Mark, Attendance.Approve, Attendance.Self,
                Exams.Read, Exams.Manage, Exams.Marks, Exams.Approve, Exams.Self,
                Finance.Read, Finance.Manage, Finance.Collect, Finance.Approve, Finance.Self,
                Lms.Read, Lms.Manage, Lms.Grade, Lms.Learn,
                Campus.LibraryRead, Campus.LibraryManage,
                Campus.HostelRead, Campus.HostelManage,
                Campus.TransportRead, Campus.TransportManage,
                Campus.Self,
                Hr.Read, Hr.Manage, Hr.Approve, Hr.Self,
                Placement.Read, Placement.Manage, Placement.Self,
                Notifications.Read, Notifications.Manage, Notifications.Self,
                ParentPortal.Portal, ParentPortal.Manage,
                StudentServices.Read, StudentServices.Manage, StudentServices.Approve, StudentServices.Self,
                Reporting.Read, Reporting.Export, Reporting.Schedule,
                Website.Read, Website.Manage, Website.Publish,
                SaasPlatform.BillingManage, SaasPlatform.DeveloperManage
            ],
            SystemRoles.Principal =>
            [
                Users.Read, Roles.Read,
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Security.AuditRead, Security.LoginHistoryRead,
                Tenant.ProfileRead,
                Administration.StructureRead, Administration.FacilitiesRead,
                Administration.CalendarRead, Administration.CalendarManage,
                Administration.CommunicationsRead, Administration.CommunicationsManage,
                Admissions.Read, Admissions.Review, Admissions.Enroll,
                Students.Read, Students.Manage, Students.Lifecycle,
                Faculty.Read, Faculty.Manage, Faculty.Approvals, Faculty.Portal,
                Timetable.Read, Timetable.Manage, Timetable.Publish,
                Attendance.Read, Attendance.Mark, Attendance.Approve,
                Exams.Read, Exams.Manage, Exams.Marks, Exams.Approve,
                Finance.Read, Finance.Approve,
                Lms.Read, Lms.Manage, Lms.Grade,
                Campus.LibraryRead, Campus.HostelRead, Campus.TransportRead,
                Hr.Read, Hr.Approve, Placement.Read,
                Notifications.Read, Notifications.Manage, Notifications.Self,
                ParentPortal.Portal, ParentPortal.Manage,
                StudentServices.Read, StudentServices.Manage, StudentServices.Approve,
                Reporting.Read, Reporting.Export, Reporting.Schedule,
                Website.Read, Website.Manage, Website.Publish,
                SaasPlatform.BillingManage, SaasPlatform.DeveloperManage
            ],
            SystemRoles.Hod =>
            [
                Users.Read,
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.StructureRead, Administration.FacilitiesRead,
                Administration.CalendarRead,
                Administration.CommunicationsRead, Administration.CommunicationsManage,
                Admissions.Read, Admissions.Review,
                Students.Read, Students.Manage, Students.Lifecycle,
                Faculty.Read, Faculty.Manage, Faculty.Approvals, Faculty.Portal,
                Timetable.Read, Timetable.Manage, Timetable.Publish,
                Attendance.Read, Attendance.Mark, Attendance.Approve,
                Exams.Read, Exams.Manage, Exams.Marks, Exams.Approve,
                Finance.Read, Finance.Approve,
                Lms.Read, Lms.Manage, Lms.Grade,
                Campus.LibraryRead, Campus.HostelRead, Campus.TransportRead,
                Hr.Read, Hr.Approve, Hr.Self, Placement.Read,
                Notifications.Read, Notifications.Self,
                ParentPortal.Portal, ParentPortal.Manage,
                StudentServices.Read, StudentServices.Manage, StudentServices.Approve,
                Reporting.Read, Reporting.Export, Reporting.Schedule,
                Website.Read, Website.Manage
            ],
            SystemRoles.Faculty =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.StructureRead,
                Administration.CalendarRead,
                Administration.CommunicationsRead,
                Students.Read, Students.Manage,
                Faculty.Portal,
                Timetable.Read,
                Attendance.Read, Attendance.Mark,
                Exams.Read, Exams.Marks,
                Lms.Read, Lms.Manage, Lms.Grade,
                Hr.Self,
                Notifications.Self,
                ParentPortal.Manage,
                StudentServices.Read, StudentServices.Approve,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.Student =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead,
                Administration.CommunicationsRead,
                Students.Portal,
                Timetable.Read,
                Attendance.Self,
                Exams.Self,
                Finance.Self,
                Lms.Learn,
                Campus.LibraryRead,
                Campus.Self,
                Placement.Read,
                Placement.Self,
                Notifications.Self,
                StudentServices.Self
            ],
            SystemRoles.Parent =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead,
                Administration.CommunicationsRead,
                Students.Portal,
                Timetable.Read,
                Attendance.Self,
                Exams.Self,
                Finance.Self,
                Lms.Read,
                Campus.LibraryRead,
                Campus.Self,
                Placement.Read,
                Notifications.Self,
                ParentPortal.Portal,
                StudentServices.Self
            ],
            SystemRoles.Accountant =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Admissions.Read, Admissions.Enroll,
                Students.Read, Students.Manage,
                Finance.Read, Finance.Manage, Finance.Collect, Finance.Approve,
                Campus.LibraryRead, Campus.HostelRead, Campus.TransportRead,
                Hr.Read, Hr.Approve,
                Notifications.Read, Notifications.Self,
                StudentServices.Read, StudentServices.Approve,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.HrManager =>
            [
                Users.Read,
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Faculty.Read, Faculty.Manage, Faculty.Approvals,
                Hr.Read, Hr.Manage, Hr.Approve, Hr.Self,
                Notifications.Read, Notifications.Self,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.Librarian =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Students.Read, Students.Manage,
                Campus.LibraryRead, Campus.LibraryManage,
                Notifications.Self,
                StudentServices.Read, StudentServices.Approve,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.HostelWarden =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Students.Read, Students.Manage,
                Campus.HostelRead, Campus.HostelManage,
                Notifications.Self,
                StudentServices.Read, StudentServices.Approve,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.TransportManager =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Students.Read, Students.Manage,
                Campus.TransportRead, Campus.TransportManage,
                Notifications.Self,
                StudentServices.Read, StudentServices.Approve,
                Reporting.Read, Reporting.Export
            ],
            SystemRoles.PlacementOfficer =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead,
                Students.Read, Students.Manage,
                Placement.Read, Placement.Manage,
                Notifications.Read, Notifications.Self,
                StudentServices.Read,
                Reporting.Read, Reporting.Export
            ],
            _ =>
            [
                Sessions.ReadOwn, Sessions.RevokeOwn,
                Administration.CalendarRead, Administration.CommunicationsRead
            ]
        };
    }
}
