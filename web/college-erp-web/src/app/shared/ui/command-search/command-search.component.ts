import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  computed,
  inject,
  model,
  signal,
  viewChild
} from '@angular/core';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ThemeService } from '@core/services/theme.service';

export interface CommandItem {
  id: string;
  label: string;
  description: string;
  category: 'Navigation' | 'Actions';
  icon: string;
  keywords: string[];
  execute: () => void;
}

@Component({
  selector: 'app-command-search',
  standalone: true,
  imports: [DialogModule, InputTextModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <p-dialog
      [(visible)]="visible"
      [modal]="true"
      [dismissableMask]="true"
      [showHeader]="false"
      [focusOnShow]="false"
      [style]="{ width: 'min(92vw, 560px)' }"
      styleClass="overflow-hidden rounded-xl"
      (onShow)="onOpen()"
    >
      <div class="flex flex-col bg-[var(--surface-card)] text-[var(--text-primary)]">
        <div class="flex items-center gap-3 px-4 py-3 border-b border-[var(--border-subtle)]">
          <i class="pi pi-search text-[var(--text-muted)] text-sm"></i>
          <input
            #searchInput
            type="text"
            [ngModel]="query()"
            (ngModelChange)="onQueryChange($event)"
            placeholder="Search pages, diagnostics, or actions..."
            class="w-full bg-transparent border-0 outline-none text-sm text-[var(--text-primary)] placeholder:text-[var(--text-muted)]"
            aria-label="Global command search"
          />
          <kbd class="text-[11px] font-mono-code px-1.5 py-0.5 rounded bg-[var(--surface-muted)] text-[var(--text-muted)] border border-[var(--border-subtle)]">
            ESC
          </kbd>
        </div>

        <div class="max-h-80 overflow-y-auto p-2" role="listbox" aria-label="Search results">
          @if (filteredCommands().length === 0) {
            <div class="py-8 text-center text-sm text-[var(--text-muted)]">
              No matching pages or actions found.
            </div>
          } @else {
            @for (cmd of filteredCommands(); track cmd.id; let idx = $index) {
              <button
                type="button"
                role="option"
                [attr.aria-selected]="selectedIndex() === idx"
                (click)="runCommand(cmd)"
                (mouseenter)="selectedIndex.set(idx)"
                class="w-full flex items-center justify-between gap-3 px-3 py-2.5 rounded-lg text-left transition-colors cursor-pointer border-0"
                [class.bg-[var(--surface-active)]]="selectedIndex() === idx"
                [class.bg-transparent]="selectedIndex() !== idx"
              >
                <div class="flex items-center gap-3 min-w-0">
                  <span
                    class="w-8 h-8 rounded-md flex items-center justify-center bg-[var(--surface-muted)] text-[var(--text-brand)] shrink-0"
                  >
                    <i [class]="cmd.icon" class="text-sm"></i>
                  </span>
                  <div class="min-w-0">
                    <div class="text-sm font-medium text-[var(--text-primary)] truncate">
                      {{ cmd.label }}
                    </div>
                    <div class="text-xs text-[var(--text-secondary)] truncate">
                      {{ cmd.description }}
                    </div>
                  </div>
                </div>
                <span class="text-[11px] font-medium px-2 py-0.5 rounded bg-[var(--surface-muted)] text-[var(--text-muted)] shrink-0">
                  {{ cmd.category }}
                </span>
              </button>
            }
          }
        </div>
      </div>
    </p-dialog>
  `
})
export class CommandSearchComponent {
  private readonly router = inject(Router);
  private readonly themeService = inject(ThemeService);

  private readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');
  readonly visible = model<boolean>(false);
  protected readonly query = signal('');
  protected readonly selectedIndex = signal(0);

  private readonly commands: CommandItem[] = [
    {
      id: 'nav-overview',
      label: 'System Overview',
      description: 'Live .NET API status, dependency health, and module registry',
      category: 'Navigation',
      icon: 'pi pi-server',
      keywords: ['status', 'health', 'api', 'dashboard', 'home'],
      execute: () => void this.router.navigateByUrl('/overview')
    },
    {
      id: 'nav-design-system',
      label: 'UI Foundation & Design System',
      description: 'Design tokens, reusable inputs, tables, loaders, and states',
      category: 'Navigation',
      icon: 'pi pi-palette',
      keywords: ['tokens', 'components', 'ui', 'buttons', 'table'],
      execute: () => void this.router.navigateByUrl('/design-system')
    },
    {
      id: 'nav-saas-dashboard',
      label: 'Multi-College SaaS Dashboard',
      description: 'Tenant KPIs, subscription revenue, pending approvals, and charts',
      category: 'Navigation',
      icon: 'pi pi-chart-bar',
      keywords: ['saas', 'colleges', 'tenants', 'mrr', 'subscriptions'],
      execute: () => void this.router.navigateByUrl('/saas/dashboard')
    },
    {
      id: 'nav-colleges',
      label: 'College Directory',
      description: 'Manage registered colleges, campuses, and lifecycle statuses',
      category: 'Navigation',
      icon: 'pi pi-building',
      keywords: ['colleges', 'tenants', 'campuses', 'approval'],
      execute: () => void this.router.navigateByUrl('/saas/colleges')
    },
    {
      id: 'nav-subscriptions',
      label: 'Subscription Plans',
      description: 'SaaS pricing plans, resource quotas, and feature bundles',
      category: 'Navigation',
      icon: 'pi pi-credit-card',
      keywords: ['plans', 'billing', 'quotas', 'subscriptions'],
      execute: () => void this.router.navigateByUrl('/saas/subscriptions')
    },
    {
      id: 'nav-college-workspace',
      label: 'My College Workspace',
      description: 'Branding, campuses, academic calendar, settings, and exports',
      category: 'Navigation',
      icon: 'pi pi-graduation-cap',
      keywords: ['workspace', 'branding', 'logo', 'campus', 'export'],
      execute: () => void this.router.navigateByUrl('/college/workspace')
    },
    {
      id: 'nav-admin-overview',
      label: 'Administration Control Center',
      description: 'College administration KPIs, catalog breakdown, and recent circulars',
      category: 'Navigation',
      icon: 'pi pi-th-large',
      keywords: ['admin', 'college', 'overview', 'kpis'],
      execute: () => void this.router.navigateByUrl('/admin/overview')
    },
    {
      id: 'nav-admin-structure',
      label: 'Academic Structure (Departments, Programs, Courses, Branches)',
      description: 'Configure institutional structure with CSV import and Excel export',
      category: 'Navigation',
      icon: 'pi pi-sitemap',
      keywords: ['departments', 'programs', 'courses', 'branches', 'import', 'excel'],
      execute: () => void this.router.navigateByUrl('/admin/structure')
    },
    {
      id: 'nav-admin-curriculum',
      label: 'Subjects & Sections',
      description: 'Manage subjects, credits, exam marks, sections, and advisors',
      category: 'Navigation',
      icon: 'pi pi-book',
      keywords: ['subjects', 'sections', 'curriculum', 'credits'],
      execute: () => void this.router.navigateByUrl('/admin/curriculum')
    },
    {
      id: 'nav-admin-facilities',
      label: 'Campuses, Buildings & Classrooms',
      description: 'Manage campuses, blocks, lecture halls, and laboratory facilities',
      category: 'Navigation',
      icon: 'pi pi-building',
      keywords: ['campuses', 'buildings', 'classrooms', 'rooms', 'labs'],
      execute: () => void this.router.navigateByUrl('/admin/facilities')
    },
    {
      id: 'nav-admin-calendar',
      label: 'Academic Calendar, Working Days & Holidays',
      description: 'Configure academic years, semesters, weekly schedule, and holidays',
      category: 'Navigation',
      icon: 'pi pi-calendar',
      keywords: ['academic year', 'semester', 'working days', 'holidays', 'calendar'],
      execute: () => void this.router.navigateByUrl('/admin/calendar')
    },
    {
      id: 'nav-admin-governance',
      label: 'Notices, Document Templates, Workflows & Settings',
      description: 'College circulars, versioned templates, approval flows, and config',
      category: 'Navigation',
      icon: 'pi pi-megaphone',
      keywords: ['notices', 'templates', 'workflows', 'approval', 'settings'],
      execute: () => void this.router.navigateByUrl('/admin/governance')
    },
    {
      id: 'nav-adm-dashboard',
      label: 'Admissions Analytics & Reports',
      description: 'Admission funnel KPIs, course quotas, revenue, and Excel reports',
      category: 'Navigation',
      icon: 'pi pi-chart-line',
      keywords: ['admissions', 'reports', 'funnel', 'enrollment'],
      execute: () => void this.router.navigateByUrl('/admissions/dashboard')
    },
    {
      id: 'nav-adm-cycles',
      label: 'Admission Cycles, Forms & Quotas',
      description: 'Configure admission announcements, custom workflows, dynamic forms & reservations',
      category: 'Navigation',
      icon: 'pi pi-sliders-v',
      keywords: ['cycle', 'form builder', 'quota', 'reservation'],
      execute: () => void this.router.navigateByUrl('/admissions/cycles')
    },
    {
      id: 'nav-adm-applications',
      label: 'Applications Review & Enrollment',
      description: 'Verify documents, check eligibility, issue offer letters & confirm Student IDs',
      category: 'Navigation',
      icon: 'pi pi-id-card',
      keywords: ['applications', 'verify', 'offer letter', 'enroll', 'student id'],
      execute: () => void this.router.navigateByUrl('/admissions/applications')
    },
    {
      id: 'nav-adm-selection',
      label: 'Entrance Exams, Merit List & Seat Allocation',
      description: 'Entrance exam scores, weighted merit ranking, counseling & waitlists',
      category: 'Navigation',
      icon: 'pi pi-check-square',
      keywords: ['entrance exam', 'merit', 'counseling', 'seat allocation', 'waitlist'],
      execute: () => void this.router.navigateByUrl('/admissions/selection')
    },
    {
      id: 'nav-adm-portal',
      label: 'Public Admission Portal',
      description: 'Browse open college admission cycles and submit online applications',
      category: 'Navigation',
      icon: 'pi pi-globe',
      keywords: ['public portal', 'apply online', 'admission form'],
      execute: () => void this.router.navigateByUrl('/admissions/portal')
    },
    {
      id: 'nav-adm-track',
      label: 'Track Admission Application',
      description: 'Look up live application timeline, preview docs & respond to offers',
      category: 'Navigation',
      icon: 'pi pi-search',
      keywords: ['track', 'status timeline', 'offer response'],
      execute: () => void this.router.navigateByUrl('/admissions/track')
    },
    {
      id: 'nav-sis-directory',
      label: 'Student Directory & Profiles',
      description: 'Search students, KPIs, bulk CSV import, Excel export, and lifecycle profiles',
      category: 'Navigation',
      icon: 'pi pi-users',
      keywords: ['students', 'directory', 'sis', 'enrollment', 'import', 'export'],
      execute: () => void this.router.navigateByUrl('/students/directory')
    },
    {
      id: 'nav-sis-operations',
      label: 'Student Lifecycle, Certificates & Requests',
      description: 'Batch promotions, student requests queue, certificates, and disciplinary log',
      category: 'Navigation',
      icon: 'pi pi-verified',
      keywords: ['promotions', 'certificates', 'requests', 'disciplinary', 'alumni'],
      execute: () => void this.router.navigateByUrl('/students/operations')
    },
    {
      id: 'nav-sis-portal',
      label: 'Student Portal Dashboard',
      description: 'Personalized academic overview, timetable, exams, fees, library, hostel & support',
      category: 'Navigation',
      icon: 'pi pi-home',
      keywords: ['student portal', 'timetable', 'attendance', 'fees', 'library', 'hostel', 'transport'],
      execute: () => void this.router.navigateByUrl('/students/portal')
    },
    {
      id: 'nav-fac-directory',
      label: 'Faculty Directory & Onboarding',
      description: 'Onboard faculty, manage qualifications, allocations, documents & workload reports',
      category: 'Navigation',
      icon: 'pi pi-briefcase',
      keywords: ['faculty', 'onboarding', 'professors', 'workload', 'import', 'export'],
      execute: () => void this.router.navigateByUrl('/faculty/directory')
    },
    {
      id: 'nav-fac-operations',
      label: 'Faculty Workload, Leaves & Substitutions',
      description: 'Daily faculty attendance, leave approvals, class substitutions, announcements & reports',
      category: 'Navigation',
      icon: 'pi pi-chart-bar',
      keywords: ['leaves', 'substitutions', 'attendance', 'workload', 'announcements', 'performance'],
      execute: () => void this.router.navigateByUrl('/faculty/operations')
    },
    {
      id: 'nav-fac-portal',
      label: 'Faculty Teaching Portal',
      description: 'Today’s classes, timetable, class attendance entry, assignments, marks entry & calendar',
      category: 'Navigation',
      icon: 'pi pi-desktop',
      keywords: ['faculty portal', 'marks', 'attendance', 'assignments', 'timetable', 'exam duties'],
      execute: () => void this.router.navigateByUrl('/faculty/portal')
    },
    {
      id: 'nav-tt-studio',
      label: 'Master Timetable Studio',
      description: 'Create schedules, allocate rooms/labs & faculty, check conflicts, publish & track versions',
      category: 'Navigation',
      icon: 'pi pi-calendar',
      keywords: ['timetable', 'rooms', 'labs', 'conflicts', 'versions', 'substitutes'],
      execute: () => void this.router.navigateByUrl('/timetable-attendance/timetables')
    },
    {
      id: 'nav-att-ops',
      label: 'Attendance Operations, QR & Biometrics',
      description: 'Manual/bulk registers, QR check-in codes, biometric punch sync, corrections & rules',
      category: 'Navigation',
      icon: 'pi pi-check-square',
      keywords: ['attendance', 'qr', 'biometric', 'bulk', 'corrections', 'rules'],
      execute: () => void this.router.navigateByUrl('/timetable-attendance/attendance')
    },
    {
      id: 'nav-att-analytics',
      label: 'Attendance Analytics, Calendar & Alerts',
      description: 'Attendance percentage charts, calendar heatmap, shortage alerts & Excel export',
      category: 'Navigation',
      icon: 'pi pi-chart-pie',
      keywords: ['analytics', 'calendar', 'shortage', 'alerts', 'parents', 'excel'],
      execute: () => void this.router.navigateByUrl('/timetable-attendance/analytics')
    },
    {
      id: 'nav-exam-dash',
      label: 'Examination Dashboard & Analytics',
      description: 'Exam cycle KPIs, grade distribution charts, pass rates & Excel export',
      category: 'Navigation',
      icon: 'pi pi-chart-line',
      keywords: ['exams', 'analytics', 'results', 'gpa', 'cgpa'],
      execute: () => void this.router.navigateByUrl('/exams/dashboard')
    },
    {
      id: 'nav-exam-setup',
      label: 'Examination Setup, Halls & Question Bank',
      description: 'Grading systems, exam timetables, hall seating, invigilators, hall tickets & papers',
      category: 'Navigation',
      icon: 'pi pi-cog',
      keywords: ['grading', 'hall ticket', 'seating', 'invigilator', 'question bank'],
      execute: () => void this.router.navigateByUrl('/exams/setup')
    },
    {
      id: 'nav-exam-marks',
      label: 'Marks Entry, Publishing & Backlogs',
      description: 'Marks grid, verification/approval, locked result publishing, revaluations & backlogs',
      category: 'Navigation',
      icon: 'pi pi-verified',
      keywords: ['marks entry', 'publish', 'revaluation', 'backlog', 'supplementary'],
      execute: () => void this.router.navigateByUrl('/exams/marks-results')
    },
    {
      id: 'nav-exam-cards',
      label: 'Printable Grade Cards & Transcripts',
      description: 'Official semester grade cards, cumulative GPA transcripts & hall tickets',
      category: 'Navigation',
      icon: 'pi pi-file-pdf',
      keywords: ['grade card', 'transcript', 'print', 'hall ticket'],
      execute: () => void this.router.navigateByUrl('/exams/grade-cards')
    },
    {
      id: 'nav-fin-dash',
      label: 'Finance Control Center & Revenue Charts',
      description: 'Fee collections, outstanding dues, concessions, refunds & exports',
      category: 'Navigation',
      icon: 'pi pi-chart-bar',
      keywords: ['finance', 'revenue', 'dues', 'collections', 'analytics'],
      execute: () => void this.router.navigateByUrl('/finance/dashboard')
    },
    {
      id: 'nav-fin-config',
      label: 'Fee Configuration, Taxes & Scholarships',
      description: 'Course/semester fees, tax rules, installment plans, concessions & student assignments',
      category: 'Navigation',
      icon: 'pi pi-sliders-h',
      keywords: ['fees', 'tax', 'gst', 'installments', 'scholarships', 'late fee'],
      execute: () => void this.router.navigateByUrl('/finance/configuration')
    },
    {
      id: 'nav-fin-ops',
      label: 'Invoices, Online/Offline Payments & Receipts',
      description: 'Invoice preview, hosted gateway checkout, offline receipts, refunds, reminders & reconciliation',
      category: 'Navigation',
      icon: 'pi pi-credit-card',
      keywords: ['invoice', 'payment', 'receipt', 'refund', 'reconciliation', 'reminder'],
      execute: () => void this.router.navigateByUrl('/finance/operations')
    },
    {
      id: 'nav-fin-ledger',
      label: 'General Ledger, Trial Balance & Accounting Export',
      description: 'Double-entry chart of accounts, journal entries, manual adjustment & Excel/CSV exports',
      category: 'Navigation',
      icon: 'pi pi-book',
      keywords: ['ledger', 'trial balance', 'journal', 'accounting', 'export'],
      execute: () => void this.router.navigateByUrl('/finance/ledger')
    },
    {
      id: 'nav-lms-catalog',
      label: 'LMS Course Catalog & Learning Hub',
      description: 'Video lessons, PDF materials, interactive quizzes, discussions & certificates',
      category: 'Navigation',
      icon: 'pi pi-graduation-cap',
      keywords: ['lms', 'courses', 'lessons', 'videos', 'quizzes', 'certificates'],
      execute: () => void this.router.navigateByUrl('/lms/catalog')
    },
    {
      id: 'nav-lms-authoring',
      label: 'LMS Instructor Authoring Studio',
      description: 'Build modules, lessons, assignments, grading, question bank & access controls',
      category: 'Navigation',
      icon: 'pi pi-pencil',
      keywords: ['authoring', 'modules', 'assignments', 'grading', 'question bank'],
      execute: () => void this.router.navigateByUrl('/lms/authoring')
    },
    {
      id: 'nav-lms-analytics',
      label: 'LMS Learning Analytics & Outcomes',
      description: 'Course completions, quiz pass rates, learner telemetry & Excel export',
      category: 'Navigation',
      icon: 'pi pi-chart-line',
      keywords: ['learning analytics', 'completion', 'progress', 'lms export'],
      execute: () => void this.router.navigateByUrl('/lms/analytics')
    },
    {
      id: 'nav-campus-library',
      label: 'Campus Library Catalog & Circulation',
      description: 'ISBN catalog, barcode scan, book issue, renewal, return penalties & reservations',
      category: 'Navigation',
      icon: 'pi pi-book',
      keywords: ['library', 'books', 'isbn', 'barcode', 'issue', 'return', 'reservation'],
      execute: () => void this.router.navigateByUrl('/campus/library')
    },
    {
      id: 'nav-campus-hostel',
      label: 'Campus Hostel & Bed Management',
      description: 'Hostel buildings, rooms, bed allocation, visitor logs, gate movements & complaints',
      category: 'Navigation',
      icon: 'pi pi-home',
      keywords: ['hostel', 'room', 'bed', 'allocation', 'visitor', 'complaint'],
      execute: () => void this.router.navigateByUrl('/campus/hostel')
    },
    {
      id: 'nav-campus-transport',
      label: 'Campus Transport Fleet & GPS',
      description: 'Vehicles, drivers, routes, stops, student passes, trips, maintenance & live GPS',
      category: 'Navigation',
      icon: 'pi pi-car',
      keywords: ['transport', 'bus', 'fleet', 'route', 'stop', 'driver', 'gps'],
      execute: () => void this.router.navigateByUrl('/campus/transport')
    },
    {
      id: 'nav-hr-employees',
      label: 'HR Workforce, Onboarding, Leaves & Exits',
      description: 'Employee directory, designations, attendance, multi-step leaves, documents & clearances',
      category: 'Navigation',
      icon: 'pi pi-briefcase',
      keywords: ['hr', 'employees', 'onboarding', 'leave', 'attendance', 'exit'],
      execute: () => void this.router.navigateByUrl('/hr/employees')
    },
    {
      id: 'nav-hr-payroll',
      label: 'HR Payroll, Statutory Rules & Payslips',
      description: 'Configurable statutory tax slabs, salary structures, monthly payroll runs & claims',
      category: 'Navigation',
      icon: 'pi pi-wallet',
      keywords: ['payroll', 'payslip', 'statutory', 'salary', 'reimbursement'],
      execute: () => void this.router.navigateByUrl('/hr/payroll')
    },
    {
      id: 'nav-placement-hub',
      label: 'Placement Drives, Offers, Internships & Alumni',
      description: 'Companies, recruiters, eligibility drives, resumes, interviews, offers & alumni career stats',
      category: 'Navigation',
      icon: 'pi pi-building',
      keywords: ['placement', 'company', 'drive', 'offer', 'internship', 'alumni', 'resume'],
      execute: () => void this.router.navigateByUrl('/placement/hub')
    },
    {
      id: 'nav-notifications-center',
      label: 'Notification & Automation Center',
      description: 'In-app inbox, channel preferences, multi-channel dispatch, templates, dead-letters & scheduled jobs',
      category: 'Navigation',
      icon: 'pi pi-bell',
      keywords: ['notifications', 'alerts', 'email', 'sms', 'whatsapp', 'push', 'templates', 'automation', 'dead-letter'],
      execute: () => void this.router.navigateByUrl('/notifications/center')
    },
    {
      id: 'nav-parent-portal',
      label: 'Parent & Guardian Portal',
      description: 'Linked student academics, attendance, results, fee dues, payments, faculty messages & meetings',
      category: 'Navigation',
      icon: 'pi pi-users',
      keywords: ['parent', 'guardian', 'ward', 'ptm', 'meeting', 'fees', 'attendance', 'progress'],
      execute: () => void this.router.navigateByUrl('/services/parent-portal')
    },
    {
      id: 'nav-student-services',
      label: 'Student Services, Certificates & Helpdesk',
      description: 'Bonafide, TC, Migration, No-Dues, approval chains, audit logs, QR certificates, grievances & tickets',
      category: 'Navigation',
      icon: 'pi pi-file-check',
      keywords: ['bonafide', 'transfer', 'migration', 'no-dues', 'grievance', 'helpdesk', 'ticket', 'certificate', 'approval'],
      execute: () => void this.router.navigateByUrl('/services/student-services')
    },
    {
      id: 'nav-verify-certificate',
      label: 'Public QR Certificate Verification',
      description: 'Validate student Bonafide, Transfer, Migration & No-Dues certificates using QR verification code',
      category: 'Navigation',
      icon: 'pi pi-qrcode',
      keywords: ['qr', 'verify', 'certificate', 'bonafide', 'sha256', 'authenticity'],
      execute: () => void this.router.navigateByUrl('/verify-certificate')
    },
    {
      id: 'nav-reporting-analytics',
      label: 'Centralized Reporting & Analytics Hub',
      description: 'Role dashboards, 13 report categories, drill-down charts, PDF/Excel exports & scheduled reports',
      category: 'Navigation',
      icon: 'pi pi-chart-bar',
      keywords: ['reporting', 'analytics', 'pdf', 'excel', 'scheduled', 'charts', 'downloads', 'dashboard'],
      execute: () => void this.router.navigateByUrl('/reporting/analytics')
    },
    {
      id: 'nav-users',
      label: 'User Management & Security Audits',
      description: 'Users directory, invitations, lockouts, and login history',
      category: 'Navigation',
      icon: 'pi pi-users',
      keywords: ['users', 'invite', 'audit', 'lockout', 'iam'],
      execute: () => void this.router.navigateByUrl('/iam/users')
    },
    {
      id: 'nav-roles',
      label: 'Role Management',
      description: 'Built-in and custom tenant-scoped roles',
      category: 'Navigation',
      icon: 'pi pi-id-card',
      keywords: ['roles', 'rbac', 'custom'],
      execute: () => void this.router.navigateByUrl('/iam/roles')
    },
    {
      id: 'nav-permissions',
      label: 'Permission Matrix',
      description: 'Assign granular module permissions per role',
      category: 'Navigation',
      icon: 'pi pi-table',
      keywords: ['permissions', 'matrix', 'access', 'claims'],
      execute: () => void this.router.navigateByUrl('/iam/permissions')
    },
    {
      id: 'nav-profile',
      label: 'User Profile',
      description: 'Personal account details, locale, and assigned roles',
      category: 'Navigation',
      icon: 'pi pi-user',
      keywords: ['profile', 'account', 'name'],
      execute: () => void this.router.navigateByUrl('/profile')
    },
    {
      id: 'nav-security',
      label: 'Security & MFA Settings',
      description: 'Change password, TOTP MFA, active device sessions',
      category: 'Navigation',
      icon: 'pi pi-shield',
      keywords: ['password', 'mfa', '2fa', 'sessions', 'devices'],
      execute: () => void this.router.navigateByUrl('/settings/security')
    },
    {
      id: 'nav-appearance',
      label: 'Appearance & Theme Settings',
      description: 'Configure light/dark mode, sidebar state, and reduced motion',
      category: 'Navigation',
      icon: 'pi pi-sliders-h',
      keywords: ['dark', 'light', 'theme', 'settings', 'motion'],
      execute: () => void this.router.navigateByUrl('/settings/appearance')
    },
    {
      id: 'nav-website-cms',
      label: 'College Website & CMS Studio',
      description: 'Configure branding, navigation menus, pages workflow, gallery, downloads, and SEO',
      category: 'Navigation',
      icon: 'pi pi-sliders-h',
      keywords: ['cms', 'website', 'seo', 'sitemap', 'branding', 'gallery', 'downloads'],
      execute: () => void this.router.navigateByUrl('/website/cms')
    },
    {
      id: 'nav-public-websites',
      label: 'Public College Websites Directory',
      description: 'Browse live public college websites published from ERP CMS',
      category: 'Navigation',
      icon: 'pi pi-globe',
      keywords: ['public website', 'campuses', 'site', 'portal'],
      execute: () => void this.router.navigateByUrl('/site')
    },
    {
      id: 'nav-saas-operations',
      label: 'SaaS Platform Operations & Control Center',
      description: 'Audit dashboard, feature flags, maintenance mode, announcements, support desk, and offboarding',
      category: 'Navigation',
      icon: 'pi pi-shield',
      keywords: ['maintenance', 'feature flags', 'audit', 'announcements', 'offboarding', 'support tickets'],
      execute: () => void this.router.navigateByUrl('/saas/operations')
    },
    {
      id: 'nav-saas-commercial',
      label: 'SaaS Commercial, Domains, Webhooks & API Hub',
      description: 'Upgrade/downgrade plans, invoices, metering, onboarding, custom domains, white-label, integrations, API keys',
      category: 'Navigation',
      icon: 'pi pi-key',
      keywords: ['upgrade', 'downgrade', 'invoices', 'custom domain', 'white label', 'webhooks', 'api keys'],
      execute: () => void this.router.navigateByUrl('/saas/commercial')
    },
    {
      id: 'act-toggle-theme',
      label: 'Toggle Light / Dark Theme',
      description: 'Switch between light and dark color schemes',
      category: 'Actions',
      icon: 'pi pi-moon',
      keywords: ['dark', 'light', 'mode', 'contrast'],
      execute: () => this.themeService.toggleDarkMode()
    },
    {
      id: 'act-openapi',
      label: 'Open API Reference (Scalar)',
      description: 'Inspect OpenAPI v1 specification in a new tab',
      category: 'Actions',
      icon: 'pi pi-book',
      keywords: ['swagger', 'openapi', 'scalar', 'docs'],
      execute: () => {
        if (typeof window !== 'undefined') {
          window.open('/scalar/v1', '_blank', 'noopener,noreferrer');
        }
      }
    }
  ];

  protected readonly filteredCommands = computed(() => {
    const q = this.query().trim().toLowerCase();
    if (!q) {
      return this.commands;
    }

    return this.commands.filter(
      (cmd) =>
        cmd.label.toLowerCase().includes(q) ||
        cmd.description.toLowerCase().includes(q) ||
        cmd.keywords.some((k) => k.includes(q))
    );
  });

  @HostListener('window:keydown', ['$event'])
  onGlobalKeydown(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      this.visible.set(!this.visible());
      return;
    }

    if (!this.visible()) {
      return;
    }

    const items = this.filteredCommands();
    if (!items.length) {
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      this.selectedIndex.update((i) => (i + 1) % items.length);
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      this.selectedIndex.update((i) => (i - 1 + items.length) % items.length);
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const target = items[this.selectedIndex()];
      if (target) {
        this.runCommand(target);
      }
    }
  }

  protected onOpen(): void {
    this.query.set('');
    this.selectedIndex.set(0);
    if (typeof window !== 'undefined') {
      window.requestAnimationFrame(() => {
        window.setTimeout(() => this.searchInput()?.nativeElement.focus(), 60);
      });
    }
  }

  protected onQueryChange(value: string): void {
    this.query.set(value);
    this.selectedIndex.set(0);
  }

  protected runCommand(cmd: CommandItem): void {
    this.visible.set(false);
    cmd.execute();
  }
}
