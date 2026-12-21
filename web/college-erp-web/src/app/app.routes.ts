import { Routes } from '@angular/router';
import { authGuard, featureGuard, guestGuard, permissionGuard } from '@core/auth/auth.guard';
import { SAAS_FEATURES } from '@core/saas/subscription-entitlement.service';
import { AppShellComponent } from '@layout/app-shell/app-shell.component';
import { AuthLayoutComponent } from '@layout/auth-layout/auth-layout.component';

export const routes: Routes = [
  {
    path: 'auth',
    component: AuthLayoutComponent,
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'login'
      },
      {
        path: 'login',
        canActivate: [guestGuard],
        loadComponent: () =>
          import('@features/auth/login/login.page').then((m) => m.LoginPageComponent),
        title: 'Sign In • CollegeERP'
      },
      {
        path: 'forgot-password',
        canActivate: [guestGuard],
        loadComponent: () =>
          import('@features/auth/forgot-password/forgot-password.page').then(
            (m) => m.ForgotPasswordPageComponent
          ),
        title: 'Forgot Password • CollegeERP'
      },
      {
        path: 'reset-password',
        loadComponent: () =>
          import('@features/auth/reset-password/reset-password.page').then(
            (m) => m.ResetPasswordPageComponent
          ),
        title: 'Reset Password • CollegeERP'
      },
      {
        path: 'verify-email',
        loadComponent: () =>
          import('@features/auth/verify-email/verify-email.page').then(
            (m) => m.VerifyEmailPageComponent
          ),
        title: 'Verify Email • CollegeERP'
      },
      {
        path: 'mfa',
        loadComponent: () =>
          import('@features/auth/mfa/mfa-verify.page').then((m) => m.MfaVerifyPageComponent),
        title: 'MFA Verification • CollegeERP'
      },
      {
        path: 'accept-invitation',
        loadComponent: () =>
          import('@features/auth/accept-invitation/accept-invitation.page').then(
            (m) => m.AcceptInvitationPageComponent
          ),
        title: 'Accept Invitation • CollegeERP'
      },
      {
        path: 'register-college',
        loadComponent: () =>
          import('@features/saas/onboarding/college-onboarding-wizard.page').then(
            (m) => m.CollegeOnboardingWizardPageComponent
          ),
        data: { publicRegistration: true },
        title: 'Register College • CollegeERP'
      }
    ]
  },
  {
    path: 'admissions/portal',
    loadComponent: () =>
      import('@features/admissions/portal/public-admission-portal.page').then(
        (m) => m.PublicAdmissionPortalPage
      ),
    title: 'Admission Portal • CollegeERP'
  },
  {
    path: 'admissions/portal/:slug',
    loadComponent: () =>
      import('@features/admissions/portal/public-admission-portal.page').then(
        (m) => m.PublicAdmissionPortalPage
      ),
    title: 'Apply Online • CollegeERP'
  },
  {
    path: 'verify-certificate',
    loadComponent: () =>
      import('@features/services-portal/certificate-verify/certificate-verify.page').then(
        (m) => m.CertificateVerifyPage
      ),
    title: 'Verify QR Certificate • CollegeERP'
  },
  {
    path: 'verify-certificate/:code',
    loadComponent: () =>
      import('@features/services-portal/certificate-verify/certificate-verify.page').then(
        (m) => m.CertificateVerifyPage
      ),
    title: 'Verify QR Certificate • CollegeERP'
  },
  {
    path: 'verify-hall-ticket',
    loadComponent: () =>
      import('@features/exams/verify-hall-ticket/hall-ticket-verify.page').then(
        (m) => m.HallTicketVerifyPage
      ),
    title: 'Verify Hall Ticket • CollegeERP'
  },
  {
    path: 'verify-hall-ticket/:ticketNumber',
    loadComponent: () =>
      import('@features/exams/verify-hall-ticket/hall-ticket-verify.page').then(
        (m) => m.HallTicketVerifyPage
      ),
    title: 'Verify Hall Ticket • CollegeERP'
  },
  {
    path: 'admissions/track',
    loadComponent: () =>
      import('@features/admissions/tracker/application-tracker.page').then(
        (m) => m.ApplicationTrackerPage
      ),
    title: 'Track Application • CollegeERP'
  },
  {
    path: 'site',
    loadComponent: () =>
      import('@features/website/public/public-website-directory.page').then(
        (m) => m.PublicWebsiteDirectoryPage
      ),
    title: 'College Websites • CollegeERP'
  },
  {
    path: 'site/:slug',
    loadComponent: () =>
      import('@features/website/public/public-college-website.page').then(
        (m) => m.PublicCollegeWebsitePage
      ),
    title: 'College Website • CollegeERP'
  },
  {
    path: 'site/:slug/p/:pageSlug',
    loadComponent: () =>
      import('@features/website/public/public-college-website.page').then(
        (m) => m.PublicCollegeWebsitePage
      ),
    title: 'College Website • CollegeERP'
  },
  {
    path: '',
    component: AppShellComponent,
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'overview'
      },
      {
        path: 'overview',
        canActivate: [authGuard],
        loadComponent: () =>
          import('@features/overview/overview.page').then((m) => m.OverviewPageComponent),
        data: { breadcrumb: 'ERP Command Center' },
        title: 'ERP Command Center • CollegeERP'
      },
      {
        path: 'design-system',
        loadComponent: () =>
          import('@features/design-system/design-system.page').then((m) => m.DesignSystemPageComponent),
        data: { breadcrumb: 'UI Foundation' },
        title: 'UI Foundation • CollegeERP'
      },
      {
        path: 'profile',
        canActivate: [authGuard],
        loadComponent: () =>
          import('@features/profile/profile.page').then((m) => m.ProfilePageComponent),
        data: { breadcrumb: 'User Profile' },
        title: 'User Profile • CollegeERP'
      },
      {
        path: 'saas',
        canActivate: [authGuard],
        data: { breadcrumb: 'SaaS Platform' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'dashboard'
          },
          {
            path: 'dashboard',
            canActivate: [permissionGuard('colleges.read')],
            loadComponent: () =>
              import('@features/saas/dashboard/saas-dashboard.page').then(
                (m) => m.SaasDashboardPageComponent
              ),
            data: { breadcrumb: 'SaaS Dashboard' },
            title: 'SaaS Dashboard • CollegeERP'
          },
          {
            path: 'colleges',
            canActivate: [permissionGuard('colleges.read')],
            loadComponent: () =>
              import('@features/saas/colleges/colleges-directory.page').then(
                (m) => m.CollegesDirectoryPageComponent
              ),
            data: { breadcrumb: 'College Directory' },
            title: 'College Directory • CollegeERP'
          },
          {
            path: 'onboarding',
            canActivate: [permissionGuard('colleges.create')],
            loadComponent: () =>
              import('@features/saas/onboarding/college-onboarding-wizard.page').then(
                (m) => m.CollegeOnboardingWizardPageComponent
              ),
            data: { breadcrumb: 'Onboard College', publicRegistration: false },
            title: 'College Onboarding • CollegeERP'
          },
          {
            path: 'colleges/:collegeId',
            canActivate: [permissionGuard('colleges.read')],
            loadComponent: () =>
              import('@features/saas/colleges/college-detail.page').then(
                (m) => m.CollegeDetailPageComponent
              ),
            data: { breadcrumb: 'College Detail', selfWorkspace: false },
            title: 'College Detail • CollegeERP'
          },
          {
            path: 'subscriptions',
            canActivate: [permissionGuard('subscriptions.read')],
            loadComponent: () =>
              import('@features/saas/subscriptions/subscriptions.page').then(
                (m) => m.SubscriptionsPageComponent
              ),
            data: { breadcrumb: 'Subscription Plans' },
            title: 'Subscription Plans • CollegeERP'
          },
          {
            path: 'features',
            canActivate: [permissionGuard('subscriptions.read')],
            loadComponent: () =>
              import('@features/saas/features/feature-management.page').then(
                (m) => m.FeatureManagementPageComponent
              ),
            data: { breadcrumb: 'Feature Management' },
            title: 'Feature Management • CollegeERP'
          },
          {
            path: 'operations',
            canActivate: [permissionGuard(['saas.platform.manage', 'saas.support.manage'])],
            loadComponent: () =>
              import('@features/saas/operations/saas-platform-operations.page').then(
                (m) => m.SaasPlatformOperationsPage
              ),
            data: { breadcrumb: 'Platform Operations' },
            title: 'SaaS Platform Operations • CollegeERP'
          },
          {
            path: 'commercial',
            canActivate: [permissionGuard(['saas.billing.manage', 'saas.developer.manage'])],
            loadComponent: () =>
              import('@features/saas/commercial/saas-commercial-hub.page').then(
                (m) => m.SaasCommercialHubPage
              ),
            data: { breadcrumb: 'Commercial & Developer Hub' },
            title: 'SaaS Commercial & API Hub • CollegeERP'
          }
        ]
      },
      {
        path: 'college/workspace',
        canActivate: [authGuard, permissionGuard('tenant.profile.read')],
        loadComponent: () =>
          import('@features/saas/colleges/college-detail.page').then(
            (m) => m.CollegeDetailPageComponent
          ),
        data: { breadcrumb: 'College Workspace', selfWorkspace: true },
        title: 'College Workspace • CollegeERP'
      },
      {
        path: 'admin',
        canActivate: [authGuard],
        data: { breadcrumb: 'College Administration' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'overview'
          },
          {
            path: 'overview',
            canActivate: [permissionGuard('admin.structure.read')],
            loadComponent: () =>
              import('@features/admin/overview/admin-overview.page').then(
                (m) => m.AdminOverviewPage
              ),
            data: { breadcrumb: 'Control Center' },
            title: 'Administration Overview • CollegeERP'
          },
          {
            path: 'structure',
            canActivate: [permissionGuard('admin.structure.read')],
            loadComponent: () =>
              import('@features/admin/structure/academic-structure.page').then(
                (m) => m.AcademicStructurePage
              ),
            data: { breadcrumb: 'Academic Structure' },
            title: 'Academic Structure • CollegeERP'
          },
          {
            path: 'curriculum',
            canActivate: [permissionGuard('admin.structure.read')],
            loadComponent: () =>
              import('@features/admin/curriculum/curriculum-sections.page').then(
                (m) => m.CurriculumSectionsPage
              ),
            data: { breadcrumb: 'Subjects & Sections' },
            title: 'Curriculum & Sections • CollegeERP'
          },
          {
            path: 'facilities',
            canActivate: [permissionGuard('admin.facilities.read')],
            loadComponent: () =>
              import('@features/admin/facilities/facilities.page').then(
                (m) => m.FacilitiesPage
              ),
            data: { breadcrumb: 'Campuses & Facilities' },
            title: 'Campuses & Facilities • CollegeERP'
          },
          {
            path: 'calendar',
            canActivate: [permissionGuard('admin.calendar.read')],
            loadComponent: () =>
              import('@features/admin/calendar/academic-calendar.page').then(
                (m) => m.AcademicCalendarPage
              ),
            data: { breadcrumb: 'Academic Calendar' },
            title: 'Academic Calendar • CollegeERP'
          },
          {
            path: 'governance',
            canActivate: [permissionGuard('admin.communications.read')],
            loadComponent: () =>
              import('@features/admin/governance/governance.page').then(
                (m) => m.GovernancePage
              ),
            data: { breadcrumb: 'Notices & Governance' },
            title: 'Notices & Governance • CollegeERP'
          }
        ]
      },
      {
        path: 'admissions',
        canActivate: [authGuard],
        data: { breadcrumb: 'Admissions' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'dashboard'
          },
          {
            path: 'dashboard',
            canActivate: [permissionGuard('admissions.read')],
            loadComponent: () =>
              import('@features/admissions/dashboard/admissions-dashboard.page').then(
                (m) => m.AdmissionsDashboardPage
              ),
            data: { breadcrumb: 'Admissions Overview' },
            title: 'Admissions Dashboard • CollegeERP'
          },
          {
            path: 'cycles',
            canActivate: [permissionGuard('admissions.read')],
            loadComponent: () =>
              import('@features/admissions/cycles/admission-cycles.page').then(
                (m) => m.AdmissionCyclesPage
              ),
            data: { breadcrumb: 'Cycles, Forms & Quotas' },
            title: 'Admission Cycles & Quotas • CollegeERP'
          },
          {
            path: 'applications',
            canActivate: [permissionGuard('admissions.read')],
            loadComponent: () =>
              import('@features/admissions/applications/applications-review.page').then(
                (m) => m.ApplicationsReviewPage
              ),
            data: { breadcrumb: 'Applications & Enrollment' },
            title: 'Applications Review • CollegeERP'
          },
          {
            path: 'selection',
            canActivate: [permissionGuard('admissions.read')],
            loadComponent: () =>
              import('@features/admissions/selection/selection-counseling.page').then(
                (m) => m.SelectionCounselingPage
              ),
            data: { breadcrumb: 'Exams, Merit & Seats' },
            title: 'Selection & Seat Allocation • CollegeERP'
          }
        ]
      },
      {
        path: 'students',
        canActivate: [authGuard],
        data: { breadcrumb: 'Student Information' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'directory'
          },
          {
            path: 'directory',
            canActivate: [permissionGuard('students.read')],
            loadComponent: () =>
              import('@features/students/directory/student-directory.page').then(
                (m) => m.StudentDirectoryPage
              ),
            data: { breadcrumb: 'Student Directory' },
            title: 'Student Directory • CollegeERP'
          },
          {
            path: 'profile/:studentId',
            canActivate: [permissionGuard('students.read')],
            loadComponent: () =>
              import('@features/students/profile/student-profile.page').then(
                (m) => m.StudentProfilePage
              ),
            data: { breadcrumb: 'Student 360° Profile' },
            title: 'Student 360° Profile • CollegeERP'
          },
          {
            path: 'operations',
            canActivate: [permissionGuard('students.read')],
            loadComponent: () =>
              import('@features/students/operations/student-operations.page').then(
                (m) => m.StudentOperationsPage
              ),
            data: { breadcrumb: 'Lifecycle, Certificates & Requests' },
            title: 'Student Lifecycle & Services • CollegeERP'
          },
          {
            path: 'portal',
            canActivate: [permissionGuard('students.portal')],
            loadComponent: () =>
              import('@features/students/portal/student-portal.page').then(
                (m) => m.StudentPortalPage
              ),
            data: { breadcrumb: 'Student Portal' },
            title: 'Student Portal • CollegeERP'
          }
        ]
      },
      {
        path: 'faculty',
        canActivate: [authGuard],
        data: { breadcrumb: 'Faculty Management' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'directory'
          },
          {
            path: 'directory',
            canActivate: [permissionGuard('faculty.read')],
            loadComponent: () =>
              import('@features/faculty/directory/faculty-directory.page').then(
                (m) => m.FacultyDirectoryPage
              ),
            data: { breadcrumb: 'Faculty Directory' },
            title: 'Faculty Directory • CollegeERP'
          },
          {
            path: 'profile/:facultyId',
            canActivate: [permissionGuard('faculty.read')],
            loadComponent: () =>
              import('@features/faculty/profile/faculty-profile.page').then(
                (m) => m.FacultyProfilePage
              ),
            data: { breadcrumb: 'Faculty 360° Profile' },
            title: 'Faculty Profile • CollegeERP'
          },
          {
            path: 'operations',
            canActivate: [permissionGuard('faculty.read')],
            loadComponent: () =>
              import('@features/faculty/operations/faculty-operations.page').then(
                (m) => m.FacultyOperationsPage
              ),
            data: { breadcrumb: 'Workload, Leaves & Reports' },
            title: 'Faculty Operations & Reports • CollegeERP'
          },
          {
            path: 'portal',
            canActivate: [permissionGuard('faculty.portal')],
            loadComponent: () =>
              import('@features/faculty/portal/faculty-portal.page').then(
                (m) => m.FacultyPortalPage
              ),
            data: { breadcrumb: 'Faculty Portal' },
            title: 'Faculty Portal • CollegeERP'
          }
        ]
      },
      {
        path: 'timetable-attendance',
        canActivate: [authGuard],
        data: { breadcrumb: 'Timetable & Attendance' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'timetables' },
          {
            path: 'timetables',
            canActivate: [permissionGuard('timetable.read')],
            loadComponent: () =>
              import('@features/timetable-attendance/timetables/timetable-builder.page').then(
                (m) => m.TimetableBuilderPage
              ),
            data: { breadcrumb: 'Timetable Studio' },
            title: 'Master Timetable Studio • CollegeERP'
          },
          {
            path: 'attendance',
            canActivate: [permissionGuard('attendance.read')],
            loadComponent: () =>
              import('@features/timetable-attendance/attendance/attendance-operations.page').then(
                (m) => m.AttendanceOperationsPage
              ),
            data: { breadcrumb: 'Attendance Operations' },
            title: 'Attendance Operations & Rules • CollegeERP'
          },
          {
            path: 'analytics',
            canActivate: [permissionGuard('attendance.read')],
            loadComponent: () =>
              import('@features/timetable-attendance/analytics/attendance-analytics.page').then(
                (m) => m.AttendanceAnalyticsPage
              ),
            data: { breadcrumb: 'Attendance Analytics' },
            title: 'Attendance Analytics & Alerts • CollegeERP'
          },
          {
            path: 'my-schedule',
            canActivate: [permissionGuard('attendance.self')],
            loadComponent: () =>
              import('@features/timetable-attendance/my-schedule/my-timetable-attendance.page').then(
                (m) => m.MyTimetableAttendancePage
              ),
            data: { breadcrumb: 'My Schedule & Attendance' },
            title: 'My Timetable & Attendance • CollegeERP'
          }
        ]
      },
      {
        path: 'exams',
        canActivate: [authGuard],
        data: { breadcrumb: 'Examinations & Results' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
          {
            path: 'dashboard',
            canActivate: [permissionGuard('exams.read')],
            loadComponent: () =>
              import('@features/exams/dashboard/exam-dashboard.page').then(
                (m) => m.ExamDashboardPage
              ),
            data: { breadcrumb: 'Exam Analytics' },
            title: 'Examination Dashboard • CollegeERP'
          },
          {
            path: 'setup',
            canActivate: [permissionGuard('exams.read')],
            loadComponent: () =>
              import('@features/exams/setup/exam-setup.page').then(
                (m) => m.ExamSetupPage
              ),
            data: { breadcrumb: 'Exam Setup & Halls' },
            title: 'Examination Setup Studio • CollegeERP'
          },
          {
            path: 'marks-results',
            canActivate: [permissionGuard('exams.read')],
            loadComponent: () =>
              import('@features/exams/marks-results/marks-and-results.page').then(
                (m) => m.MarksAndResultsPage
              ),
            data: { breadcrumb: 'Marks & Publishing' },
            title: 'Marks Entry & Results • CollegeERP'
          },
          {
            path: 'grade-cards',
            canActivate: [permissionGuard('exams.self')],
            loadComponent: () =>
              import('@features/exams/grade-cards/grade-card-transcript.page').then(
                (m) => m.GradeCardTranscriptPage
              ),
            data: { breadcrumb: 'Grade Cards & Transcripts' },
            title: 'Grade Cards & Transcripts • CollegeERP'
          }
        ]
      },
      {
        path: 'finance',
        canActivate: [authGuard],
        data: { breadcrumb: 'Finance & Accounts' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
          {
            path: 'dashboard',
            canActivate: [permissionGuard('finance.read')],
            loadComponent: () =>
              import('@features/finance/dashboard/finance-dashboard.page').then(
                (m) => m.FinanceDashboardPage
              ),
            data: { breadcrumb: 'Finance Analytics' },
            title: 'Finance Control Center • CollegeERP'
          },
          {
            path: 'configuration',
            canActivate: [permissionGuard('finance.read')],
            loadComponent: () =>
              import('@features/finance/configuration/fee-configuration.page').then(
                (m) => m.FeeConfigurationPage
              ),
            data: { breadcrumb: 'Fee Configuration' },
            title: 'Fee Configuration Studio • CollegeERP'
          },
          {
            path: 'operations',
            canActivate: [permissionGuard(['finance.read', 'finance.self'])],
            loadComponent: () =>
              import('@features/finance/operations/payments-and-invoices.page').then(
                (m) => m.PaymentsAndInvoicesPage
              ),
            data: { breadcrumb: 'Invoices & Payments' },
            title: 'Invoices, Collection & Dues • CollegeERP'
          },
          {
            path: 'ledger',
            canActivate: [permissionGuard('finance.read')],
            loadComponent: () =>
              import('@features/finance/ledger/ledger-and-reports.page').then(
                (m) => m.LedgerAndReportsPage
              ),
            data: { breadcrumb: 'General Ledger & Reports' },
            title: 'General Ledger & Financial Reports • CollegeERP'
          }
        ]
      },
      {
        path: 'lms',
        canActivate: [authGuard],
        data: { breadcrumb: 'Learning (LMS)' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'catalog' },
          {
            path: 'catalog',
            canActivate: [permissionGuard(['lms.read', 'lms.learn'])],
            loadComponent: () =>
              import('@features/lms/catalog/lms-catalog.page').then((m) => m.LmsCatalogPage),
            data: { breadcrumb: 'Course Catalog' },
            title: 'LMS Course Catalog • CollegeERP'
          },
          {
            path: 'courses/:courseId',
            canActivate: [permissionGuard(['lms.read', 'lms.learn'])],
            loadComponent: () =>
              import('@features/lms/player/lms-course-player.page').then((m) => m.LmsCoursePlayerPage),
            data: { breadcrumb: 'Course Player' },
            title: 'Course Learning Workspace • CollegeERP'
          },
          {
            path: 'authoring',
            canActivate: [permissionGuard('lms.manage')],
            loadComponent: () =>
              import('@features/lms/authoring/lms-authoring.page').then((m) => m.LmsAuthoringPage),
            data: { breadcrumb: 'Instructor Studio' },
            title: 'LMS Instructor Authoring Studio • CollegeERP'
          },
          {
            path: 'analytics',
            canActivate: [permissionGuard('lms.read')],
            loadComponent: () =>
              import('@features/lms/analytics/lms-analytics.page').then((m) => m.LmsAnalyticsPage),
            data: { breadcrumb: 'Learning Analytics' },
            title: 'LMS Learning Analytics • CollegeERP'
          }
        ]
      },
      {
        path: 'campus',
        canActivate: [authGuard],
        data: { breadcrumb: 'Campus Operations' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'library' },
          {
            path: 'library',
            canActivate: [permissionGuard(['campus.library.read', 'campus.self']), featureGuard(SAAS_FEATURES.LIBRARY_MANAGEMENT)],
            loadComponent: () =>
              import('@features/campus/library/library-management.page').then(
                (m) => m.LibraryManagementPage
              ),
            data: { breadcrumb: 'Library Operations' },
            title: 'Library Catalog & Circulation • CollegeERP'
          },
          {
            path: 'hostel',
            canActivate: [permissionGuard(['campus.hostel.read', 'campus.self']), featureGuard(SAAS_FEATURES.HOSTEL_MANAGEMENT)],
            loadComponent: () =>
              import('@features/campus/hostel/hostel-management.page').then(
                (m) => m.HostelManagementPage
              ),
            data: { breadcrumb: 'Hostel Management' },
            title: 'Hostel Buildings & Allocations • CollegeERP'
          },
          {
            path: 'transport',
            canActivate: [permissionGuard(['campus.transport.read', 'campus.self']), featureGuard(SAAS_FEATURES.TRANSPORT_MANAGEMENT)],
            loadComponent: () =>
              import('@features/campus/transport/transport-management.page').then(
                (m) => m.TransportManagementPage
              ),
            data: { breadcrumb: 'Transport Fleet' },
            title: 'Transport Fleet, Routes & GPS • CollegeERP'
          }
        ]
      },
      {
        path: 'hr',
        canActivate: [authGuard],
        data: { breadcrumb: 'HR & Payroll' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'employees' },
          {
            path: 'employees',
            canActivate: [permissionGuard(['hr.read', 'hr.self'])],
            loadComponent: () =>
              import('@features/hr-placement/hr-workspace/hr-workspace.page').then(
                (m) => m.HrWorkspacePage
              ),
            data: { breadcrumb: 'Workforce & Leaves' },
            title: 'HR Employees, Onboarding & Leaves • CollegeERP'
          },
          {
            path: 'payroll',
            canActivate: [permissionGuard(['hr.read', 'hr.self'])],
            loadComponent: () =>
              import('@features/hr-placement/hr-payroll/hr-payroll.page').then(
                (m) => m.HrPayrollPage
              ),
            data: { breadcrumb: 'Payroll & Statutory' },
            title: 'Payroll, Statutory Rules & Payslips • CollegeERP'
          }
        ]
      },
      {
        path: 'placement',
        canActivate: [authGuard],
        data: { breadcrumb: 'Placement' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'hub' },
          {
            path: 'hub',
            canActivate: [permissionGuard(['placement.read', 'placement.self']), featureGuard(SAAS_FEATURES.PLACEMENT_PORTAL)],
            loadComponent: () =>
              import('@features/hr-placement/placement-hub/placement-portal.page').then(
                (m) => m.PlacementPortalPage
              ),
            data: { breadcrumb: 'Career & Placement Hub' },
            title: 'Placement Drives, Offers & Alumni • CollegeERP'
          }
        ]
      },
      {
        path: 'notifications',
        canActivate: [authGuard],
        data: { breadcrumb: 'Notifications' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'center' },
          {
            path: 'center',
            canActivate: [permissionGuard(['notifications.self', 'notifications.read'])],
            loadComponent: () =>
              import('@features/notifications/notification-center.page').then(
                (m) => m.NotificationCenterPage
              ),
            data: { breadcrumb: 'Notification Center' },
            title: 'Notification & Automation Center • CollegeERP'
          }
        ]
      },
      {
        path: 'services',
        canActivate: [authGuard],
        data: { breadcrumb: 'Parent & Student Services' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'student-services' },
          {
            path: 'parent-portal',
            canActivate: [permissionGuard(['parent.portal', 'parent.manage']), featureGuard(SAAS_FEATURES.PARENT_PORTAL)],
            loadComponent: () =>
              import('@features/services-portal/parent-portal/parent-portal.page').then(
                (m) => m.ParentPortalPage
              ),
            data: { breadcrumb: 'Parent Portal' },
            title: 'Parent & Guardian Portal • CollegeERP'
          },
          {
            path: 'student-services',
            canActivate: [permissionGuard(['services.self', 'services.read'])],
            loadComponent: () =>
              import('@features/services-portal/student-services/student-services.page').then(
                (m) => m.StudentServicesPage
              ),
            data: { breadcrumb: 'Student Services' },
            title: 'Student Services, Certificates & Helpdesk • CollegeERP'
          }
        ]
      },
      {
        path: 'reporting',
        canActivate: [authGuard],
        data: { breadcrumb: 'Reporting & Analytics' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'analytics' },
          {
            path: 'analytics',
            canActivate: [permissionGuard('reporting.read'), featureGuard(SAAS_FEATURES.ADVANCED_ANALYTICS)],
            loadComponent: () =>
              import('@features/reporting/reporting-hub.page').then(
                (m) => m.ReportingHubPage
              ),
            data: { breadcrumb: 'Analytics Hub' },
            title: 'Reporting & Analytics Hub • CollegeERP'
          }
        ]
      },
      {
        path: 'website',
        canActivate: [authGuard],
        data: { breadcrumb: 'Website & CMS' },
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'cms' },
          {
            path: 'cms',
            canActivate: [permissionGuard('website.read')],
            loadComponent: () =>
              import('@features/website/cms/website-cms.page').then(
                (m) => m.WebsiteCmsPage
              ),
            data: { breadcrumb: 'Website CMS Studio' },
            title: 'College Website & CMS Studio • CollegeERP'
          }
        ]
      },
      {
        path: 'iam',
        canActivate: [authGuard],
        data: { breadcrumb: 'Identity & Access' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'users'
          },
          {
            path: 'users',
            canActivate: [permissionGuard('users.read')],
            loadComponent: () =>
              import('@features/iam/users/users.page').then((m) => m.UsersPageComponent),
            data: { breadcrumb: 'User Management' },
            title: 'User Management • CollegeERP'
          },
          {
            path: 'roles',
            canActivate: [permissionGuard('roles.read')],
            loadComponent: () =>
              import('@features/iam/roles/roles.page').then((m) => m.RolesPageComponent),
            data: { breadcrumb: 'Role Management' },
            title: 'Role Management • CollegeERP'
          },
          {
            path: 'permissions',
            canActivate: [permissionGuard('roles.read')],
            loadComponent: () =>
              import('@features/iam/permissions/permission-matrix.page').then(
                (m) => m.PermissionMatrixPageComponent
              ),
            data: { breadcrumb: 'Permission Matrix' },
            title: 'Permission Matrix • CollegeERP'
          }
        ]
      },
      {
        path: 'settings',
        data: { breadcrumb: 'Settings' },
        children: [
          {
            path: '',
            pathMatch: 'full',
            redirectTo: 'appearance'
          },
          {
            path: 'appearance',
            loadComponent: () =>
              import('@features/settings/appearance-settings.page').then(
                (m) => m.AppearanceSettingsPageComponent
              ),
            data: { breadcrumb: 'Appearance' },
            title: 'Appearance Settings • CollegeERP'
          },
          {
            path: 'security',
            canActivate: [authGuard],
            loadComponent: () =>
              import('@features/settings/security-settings.page').then(
                (m) => m.SecuritySettingsPageComponent
              ),
            data: { breadcrumb: 'Security Settings' },
            title: 'Security Settings • CollegeERP'
          }
        ]
      },
      {
        path: '**',
        loadComponent: () =>
          import('@features/not-found/not-found.page').then((m) => m.NotFoundPageComponent),
        data: { breadcrumb: 'Not Found' },
        title: 'Page Not Found • CollegeERP'
      }
    ]
  }
];
