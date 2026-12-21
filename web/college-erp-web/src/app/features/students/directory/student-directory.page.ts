import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicYear, Branch, Course, Section, Semester } from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import {
  StudentAnalytics,
  StudentGender,
  StudentListItem,
  StudentStatus
} from '@core/students/students.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BulkImportDialogComponent } from '@shared/ui/bulk-import-dialog/bulk-import-dialog.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-student-directory-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    DonutChartComponent,
    BarChartComponent,
    DataTableComponent,
    StatusBadgeComponent,
    ErrorStateComponent,
    BulkImportDialogComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Student Information System"
        title="Student Directory & Lifecycle"
        subtitle="Manage enrolled student profiles, academic standing, ID cards, bulk CSV imports, Excel exports, and lifecycle transitions."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/students/operations" class="no-underline">
            <p-button label="Requests & Certificates" icon="pi pi-verified" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Import CSV" icon="pi pi-upload" severity="secondary" [outlined]="true" size="small" (onClick)="importOpen.set(true)" />
          <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportStudents()" />
          <p-button label="Enroll Student" icon="pi pi-user-plus" size="small" (onClick)="openCreateModal()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Total Students"
            [value]="analytics() ? '' + analytics()!.totalStudents : '—'"
            [hint]="analytics() ? analytics()!.activeStudents + ' active · ' + analytics()!.alumniStudents + ' alumni' : ''"
            icon="pi pi-users"
            [loading]="loading()"
          />
          <app-metric-card
            label="Average Attendance"
            [value]="analytics() ? analytics()!.averageAttendancePercentage + '%' : '—'"
            [hint]="analytics() ? 'Average CGPA: ' + analytics()!.averageGpa : ''"
            icon="pi pi-check-circle"
            badgeLabel="Standing"
            badgeTone="success"
            [loading]="loading()"
          />
          <app-metric-card
            label="Campus Services"
            [value]="analytics() ? analytics()!.hostelResidents + ' Hostel · ' + analytics()!.transportUsers + ' Bus' : '—'"
            hint="Resident & fleet allocations"
            icon="pi pi-building"
            [loading]="loading()"
          />
          <app-metric-card
            label="Open Requests / Cases"
            [value]="analytics() ? analytics()!.openRequestsCount + ' / ' + analytics()!.openDisciplinaryCount : '—'"
            [hint]="analytics() ? analytics()!.suspendedStudents + ' suspended · ' + analytics()!.withdrawnOrTransferredStudents + ' exited' : ''"
            icon="pi pi-inbox"
            badgeTone="warning"
            [loading]="loading()"
          />
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Student Lifecycle Distribution</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Active, suspended, withdrawn, transferred, and alumni share</p>
            </div>
            <app-donut-chart [slices]="statusSlices()" centerLabel="Students" ariaLabel="Student status distribution" />
          </section>

          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Enrollment by Course</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Cohort strength across active academic programs</p>
            </div>
            <app-bar-chart [data]="courseBars()" ariaLabel="Enrollment by course" />
          </section>
        </div>

        <app-data-table
          title="Enrolled Students"
          subtitle="Click any student to open their 360° profile, guardians, documents, ID card, registrations, and lifecycle controls."
          [columns]="columns"
          [rows]="tableRows()"
          [loading]="tableLoading()"
          [lazy]="true"
          [totalRecords]="totalRecords()"
          [pageSize]="query.pageSize"
          searchPlaceholder="Search ID, name, email, phone..."
          emptyTitle="No students found"
          emptyDescription="Create a student record, import via CSV, or confirm an admission enrollment to populate the directory."
          (queryChange)="onTableQueryChange($event)"
        >
          <div table-actions class="flex flex-wrap items-center gap-2">
            <label for="stu-filter-status" class="sr-only">Filter by status</label>
            <p-select
              inputId="stu-filter-status"
              [options]="statusOptions"
              optionLabel="label"
              optionValue="value"
              [(ngModel)]="query.status"
              (ngModelChange)="loadStudents()"
              [showClear]="true"
              placeholder="All statuses"
              styleClass="w-40 text-xs"
            />
            <label for="stu-filter-course" class="sr-only">Filter by course</label>
            <p-select
              inputId="stu-filter-course"
              [options]="courses()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="query.courseId"
              (ngModelChange)="loadStudents()"
              [showClear]="true"
              placeholder="All courses"
              styleClass="w-44 text-xs"
            />
          </div>

          <ng-template #rowTemplate let-row>
            <tr class="cursor-pointer hover:bg-[var(--surface-hover)] transition-colors" (click)="openProfile(row.id)">
              <td class="font-mono text-xs font-semibold text-[var(--text-brand)]">{{ row.studentIdNumber }}</td>
              <td>
                <div class="font-medium text-sm text-[var(--text-primary)]">{{ row.fullName }}</div>
                <div class="text-xs text-[var(--text-muted)]">{{ row.email }}</div>
              </td>
              <td>
                <div class="text-xs font-medium">{{ row.courseName }}</div>
                <div class="text-[11px] text-[var(--text-secondary)]">
                  @if (row.branchName) { {{ row.branchName }} · } Year {{ row.currentYearOfStudy }} ({{ row.batchLabel }})
                </div>
              </td>
              <td class="text-xs">
                <div class="flex items-center gap-2">
                  <span>{{ row.attendancePercentage | number: '1.0-1' }}%</span>
                  <span class="text-[var(--text-muted)]">· {{ row.cumulativeGpa | number: '1.2-2' }} GPA</span>
                </div>
              </td>
              <td>
                <app-status-badge [label]="row.status" [tone]="statusTone(row.status)" />
              </td>
              <td class="text-right">
                <a [routerLink]="['/students/profile', row.id]" (click)="$event.stopPropagation()" class="no-underline">
                  <p-button label="360° Profile" icon="pi pi-arrow-right" [text]="true" size="small" />
                </a>
              </td>
            </tr>
          </ng-template>
        </app-data-table>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="createModalOpen" header="Enroll New Student Profile" [modal]="true" [style]="{ width: '44rem', maxWidth: '95vw' }">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label for="cs-fn" class="block text-xs font-medium mb-1">First Name *</label>
            <input id="cs-fn" pInputText [(ngModel)]="createForm.firstName" class="w-full" />
          </div>
          <div>
            <label for="cs-ln" class="block text-xs font-medium mb-1">Last Name *</label>
            <input id="cs-ln" pInputText [(ngModel)]="createForm.lastName" class="w-full" />
          </div>
          <div>
            <label for="cs-em" class="block text-xs font-medium mb-1">Email *</label>
            <input id="cs-em" type="email" pInputText [(ngModel)]="createForm.email" class="w-full" />
          </div>
          <div>
            <label for="cs-ph" class="block text-xs font-medium mb-1">Phone Number *</label>
            <input id="cs-ph" pInputText [(ngModel)]="createForm.phoneNumber" class="w-full" />
          </div>
          <div>
            <label for="cs-dob" class="block text-xs font-medium mb-1">Date of Birth *</label>
            <input id="cs-dob" type="date" pInputText [(ngModel)]="createForm.dateOfBirth" class="w-full" />
          </div>
          <div>
            <label for="cs-gen" class="block text-xs font-medium mb-1">Gender</label>
            <p-select inputId="cs-gen" [options]="genderOptions" optionLabel="label" optionValue="value" [(ngModel)]="createForm.gender" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-course" class="block text-xs font-medium mb-1">Course *</label>
            <p-select inputId="cs-course" [options]="courses()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.courseId" placeholder="Select course" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-branch" class="block text-xs font-medium mb-1">Branch</label>
            <p-select inputId="cs-branch" [options]="branches()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.branchId" [showClear]="true" placeholder="Optional branch" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-ay" class="block text-xs font-medium mb-1">Academic Year *</label>
            <p-select inputId="cs-ay" [options]="academicYears()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.academicYearId" placeholder="Select academic year" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-sem" class="block text-xs font-medium mb-1">Semester</label>
            <p-select inputId="cs-sem" [options]="semesters()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.currentSemesterId" [showClear]="true" placeholder="Optional semester" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-sec" class="block text-xs font-medium mb-1">Section</label>
            <p-select inputId="cs-sec" [options]="sections()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.sectionId" [showClear]="true" placeholder="Optional section" styleClass="w-full" />
          </div>
          <div>
            <label for="cs-batch" class="block text-xs font-medium mb-1">Batch Label *</label>
            <input id="cs-batch" pInputText [(ngModel)]="createForm.batchLabel" class="w-full" placeholder="2026-2030" />
          </div>
          <div>
            <label for="cs-yr" class="block text-xs font-medium mb-1">Year of Study *</label>
            <input id="cs-yr" type="number" min="1" max="10" pInputText [(ngModel)]="createForm.currentYearOfStudy" class="w-full" />
          </div>
          <div>
            <label for="cs-adm" class="block text-xs font-medium mb-1">Admission Date *</label>
            <input id="cs-adm" type="date" pInputText [(ngModel)]="createForm.admissionDate" class="w-full" />
          </div>
          <div class="sm:col-span-2">
            <label for="cs-addr" class="block text-xs font-medium mb-1">Address Line 1 *</label>
            <input id="cs-addr" pInputText [(ngModel)]="createForm.addressLine1" class="w-full" />
          </div>
          <div>
            <label for="cs-city" class="block text-xs font-medium mb-1">City *</label>
            <input id="cs-city" pInputText [(ngModel)]="createForm.city" class="w-full" />
          </div>
          <div>
            <label for="cs-state" class="block text-xs font-medium mb-1">State *</label>
            <input id="cs-state" pInputText [(ngModel)]="createForm.state" class="w-full" />
          </div>
          <div>
            <label for="cs-country" class="block text-xs font-medium mb-1">Country *</label>
            <input id="cs-country" pInputText [(ngModel)]="createForm.country" class="w-full" />
          </div>
          <div>
            <label for="cs-id" class="block text-xs font-medium mb-1">Custom Student ID (optional)</label>
            <input id="cs-id" pInputText [(ngModel)]="createForm.studentIdNumber" class="w-full" placeholder="Auto-generated if blank" />
          </div>
        </div>
        <div class="flex justify-end gap-2 mt-5">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="createModalOpen = false" />
          <p-button
            label="Create Student"
            icon="pi pi-check"
            [loading]="saving()"
            [disabled]="!createForm.firstName || !createForm.lastName || !createForm.email || !createForm.courseId || !createForm.academicYearId"
            (onClick)="submitCreate()"
          />
        </div>
      </p-dialog>

      <app-bulk-import-dialog
        [visible]="importOpen()"
        (visibleChange)="importOpen.set($event)"
        title="Bulk Import Students (CSV)"
        [columns]="importColumns"
        sampleFileName="students-sample.csv"
        [sampleCsvContent]="sampleCsv"
        [importHandler]="importHandler"
        (completed)="loadAll()"
      />
    </div>
  `
})
export class StudentDirectoryPage implements OnInit {
  private readonly studentsApi = inject(StudentsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly tableLoading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly importOpen = signal(false);

  protected readonly analytics = signal<StudentAnalytics | null>(null);
  protected readonly students = signal<StudentListItem[]>([]);
  protected readonly tableRows = computed(
    () => this.students() as unknown as Record<string, unknown>[]
  );
  protected readonly totalRecords = signal(0);

  protected readonly courses = signal<Course[]>([]);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly academicYears = signal<AcademicYear[]>([]);
  protected readonly semesters = signal<Semester[]>([]);
  protected readonly sections = signal<Section[]>([]);

  protected createModalOpen = false;

  protected query: {
    status: StudentStatus | null;
    courseId: string | null;
    searchTerm: string;
    sortBy: string;
    sortDirection: 'asc' | 'desc';
    pageNumber: number;
    pageSize: number;
  } = {
    status: null,
    courseId: null,
    searchTerm: '',
    sortBy: 'createdAt',
    sortDirection: 'desc',
    pageNumber: 1,
    pageSize: 20
  };

  protected createForm: {
    studentIdNumber: string;
    firstName: string;
    lastName: string;
    email: string;
    phoneNumber: string;
    dateOfBirth: string;
    gender: StudentGender;
    addressLine1: string;
    city: string;
    state: string;
    country: string;
    courseId: string;
    branchId: string | null;
    academicYearId: string;
    currentSemesterId: string | null;
    sectionId: string | null;
    currentYearOfStudy: number;
    batchLabel: string;
    admissionDate: string;
  } = {
    studentIdNumber: '',
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    dateOfBirth: '2006-05-15',
    gender: 'Unspecified',
    addressLine1: '',
    city: '',
    state: '',
    country: 'India',
    courseId: '',
    branchId: null,
    academicYearId: '',
    currentSemesterId: null,
    sectionId: null,
    currentYearOfStudy: 1,
    batchLabel: '2026-2030',
    admissionDate: new Date().toISOString().slice(0, 10)
  };

  protected readonly columns: DataTableColumn[] = [
    { field: 'studentIdNumber', header: 'Student ID', sortable: true, width: '10rem' },
    { field: 'firstName', header: 'Student', sortable: true },
    { field: 'course', header: 'Academic Program', sortable: false },
    { field: 'attendancePercentage', header: 'Standing', sortable: true },
    { field: 'status', header: 'Status', sortable: false },
    { field: 'actions', header: '', align: 'right', width: '9rem' }
  ];

  protected readonly statusOptions: { label: string; value: StudentStatus }[] = [
    { label: 'Active', value: 'Active' },
    { label: 'On Leave', value: 'OnLeave' },
    { label: 'Suspended', value: 'Suspended' },
    { label: 'Withdrawn', value: 'Withdrawn' },
    { label: 'Transferred Out', value: 'TransferredOut' },
    { label: 'Alumni', value: 'Alumni' }
  ];

  protected readonly genderOptions: { label: string; value: StudentGender }[] = [
    { label: 'Female', value: 'Female' },
    { label: 'Male', value: 'Male' },
    { label: 'Non-Binary', value: 'NonBinary' },
    { label: 'Prefer Not To Say', value: 'PreferNotToSay' },
    { label: 'Unspecified', value: 'Unspecified' }
  ];

  protected readonly importColumns = [
    'FirstName',
    'LastName',
    'Email',
    'PhoneNumber',
    'CourseCode',
    'AcademicYearCode',
    'YearOfStudy',
    'BatchLabel'
  ];

  protected readonly sampleCsv =
    'FirstName,LastName,Email,PhoneNumber,CourseCode,AcademicYearCode,YearOfStudy,BatchLabel\nAvery,Lin,avery.lin@college.edu,555-0190,BTCS,2026-27,1,2026-2030\n';

  protected readonly importHandler = (file: File) =>
    this.studentsApi.bulkImportStudents(this.context.selectedCollegeId(), file);

  protected readonly statusSlices = computed<ChartSlice[]>(() => {
    const colors: Record<StudentStatus, string> = {
      Active: '#10b981',
      OnLeave: '#3b82f6',
      Suspended: '#f59e0b',
      Withdrawn: '#ef4444',
      TransferredOut: '#8b5cf6',
      Alumni: '#6366f1'
    };
    return (this.analytics()?.byStatus ?? []).map((item) => ({
      label: item.label,
      count: item.count,
      colorToken: colors[item.status] ?? '#64748b'
    }));
  });

  protected readonly courseBars = computed<BarDatum[]>(() =>
    (this.analytics()?.byCourse ?? []).map((c) => ({
      label: c.courseName,
      value: c.count
    }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async onCollegeChanged(): Promise<void> {
    this.query.pageNumber = 1;
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [ana, crs, br, ay, sem, sec] = await Promise.all([
        firstValueFrom(this.studentsApi.getAnalytics(collegeId)),
        firstValueFrom(this.adminApi.getCourses({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getBranches({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getAcademicYears({ collegeId, pageNumber: 1, pageSize: 50 })),
        firstValueFrom(this.adminApi.getSemesters({ collegeId, pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.adminApi.getSections({ collegeId, pageNumber: 1, pageSize: 100 }))
      ]);

      this.analytics.set(ana);
      this.courses.set(crs.items);
      this.branches.set(br.items);
      this.academicYears.set(ay.items);
      this.semesters.set(sem.items);
      this.sections.set(sec.items);
      await this.loadStudents();
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadStudents(): Promise<void> {
    this.tableLoading.set(true);
    try {
      const res = await firstValueFrom(
        this.studentsApi.getStudents({
          collegeId: this.context.selectedCollegeId(),
          status: this.query.status,
          courseId: this.query.courseId,
          searchTerm: this.query.searchTerm,
          sortBy: this.query.sortBy,
          sortDirection: this.query.sortDirection,
          pageNumber: this.query.pageNumber,
          pageSize: this.query.pageSize
        })
      );
      this.students.set(res.items);
      this.totalRecords.set(res.totalCount);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.tableLoading.set(false);
    }
  }

  onTableQueryChange(ev: DataTableQueryChange): void {
    this.query.pageNumber = ev.pageNumber;
    this.query.pageSize = ev.pageSize;
    this.query.searchTerm = ev.searchTerm;
    if (ev.sortBy) {
      this.query.sortBy = ev.sortBy;
    }
    this.query.sortDirection = ev.sortDirection;
    void this.loadStudents();
  }

  openCreateModal(): void {
    this.createForm = {
      studentIdNumber: '',
      firstName: '',
      lastName: '',
      email: '',
      phoneNumber: '',
      dateOfBirth: '2006-05-15',
      gender: 'Unspecified',
      addressLine1: '',
      city: '',
      state: '',
      country: 'India',
      courseId: this.courses()[0]?.id ?? '',
      branchId: null,
      academicYearId: this.academicYears()[0]?.id ?? '',
      currentSemesterId: this.semesters()[0]?.id ?? null,
      sectionId: null,
      currentYearOfStudy: 1,
      batchLabel: '2026-2030',
      admissionDate: new Date().toISOString().slice(0, 10)
    };
    this.createModalOpen = true;
  }

  async submitCreate(): Promise<void> {
    this.saving.set(true);
    try {
      const created = await firstValueFrom(
        this.studentsApi.createStudent({
          collegeId: this.context.selectedCollegeId(),
          studentIdNumber: this.createForm.studentIdNumber || null,
          firstName: this.createForm.firstName,
          lastName: this.createForm.lastName,
          email: this.createForm.email,
          phoneNumber: this.createForm.phoneNumber,
          dateOfBirth: this.createForm.dateOfBirth,
          gender: this.createForm.gender,
          addressLine1: this.createForm.addressLine1,
          city: this.createForm.city,
          state: this.createForm.state,
          country: this.createForm.country,
          courseId: this.createForm.courseId,
          branchId: this.createForm.branchId,
          academicYearId: this.createForm.academicYearId,
          currentSemesterId: this.createForm.currentSemesterId,
          sectionId: this.createForm.sectionId,
          currentYearOfStudy: Number(this.createForm.currentYearOfStudy),
          batchLabel: this.createForm.batchLabel,
          admissionDate: this.createForm.admissionDate
        })
      );
      this.createModalOpen = false;
      this.toast.success('Student enrolled', `${created.fullName} (${created.studentIdNumber})`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Creation failed', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async exportStudents(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.studentsApi.exportStudents({
          collegeId: this.context.selectedCollegeId(),
          status: this.query.status,
          searchTerm: this.query.searchTerm
        })
      );
      this.adminApi.downloadBlob(blob, 'students-directory.xlsx');
    } catch (err) {
      this.toast.error('Export failed', parseApiError(err).detail);
    }
  }

  openProfile(studentId: string): void {
    void this.router.navigate(['/students/profile', studentId]);
  }

  statusTone(status: StudentStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'OnLeave':
        return 'info';
      case 'Suspended':
        return 'warning';
      case 'Withdrawn':
      case 'TransferredOut':
        return 'danger';
      case 'Alumni':
        return 'neutral';
    }
  }
}
