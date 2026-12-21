import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { Department } from '@core/admin/admin.models';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import {
  EmploymentType,
  FacultyDesignation,
  FacultyListItem,
  FacultyReport,
  FacultyStatus
} from '@core/faculty/faculty.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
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
  selector: 'app-faculty-directory-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    CheckboxModule,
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
        eyebrow="Faculty Administration"
        title="Faculty Directory & Onboarding"
        subtitle="Onboard faculty members, track qualifications and department assignments, balance weekly workload, and export reports."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/faculty/operations" class="no-underline">
            <p-button label="Workload, Leaves & Reports" icon="pi pi-chart-bar" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Import CSV" icon="pi pi-upload" severity="secondary" [outlined]="true" size="small" (onClick)="importOpen.set(true)" />
          <p-button label="Export Excel" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportFaculty()" />
          <p-button label="Onboard Faculty" icon="pi pi-user-plus" size="small" (onClick)="openCreateModal()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Total Faculty"
            [value]="report() ? '' + report()!.totalFaculty : '—'"
            [hint]="report() ? report()!.activeFaculty + ' active · ' + report()!.onboardingFaculty + ' onboarding' : ''"
            icon="pi pi-briefcase"
            [loading]="loading()"
          />
          <app-metric-card
            label="Avg Weekly Workload"
            [value]="report() ? report()!.averageWeeklyWorkloadHours + ' hrs' : '—'"
            [hint]="report() ? report()!.averageWorkloadUtilizationPercentage + '% avg capacity · ' + report()!.overloadedFacultyCount + ' overloaded' : ''"
            icon="pi pi-clock"
            [badgeLabel]="report() && report()!.overloadedFacultyCount > 0 ? 'Alert' : 'Balanced'"
            [badgeTone]="report() && report()!.overloadedFacultyCount > 0 ? 'warning' : 'success'"
            [loading]="loading()"
          />
          <app-metric-card
            label="Attendance Rate"
            [value]="report() ? report()!.attendanceRatePercentage + '%' : '—'"
            [hint]="report() ? report()!.pendingLeaveRequestsCount + ' pending leave requests' : ''"
            icon="pi pi-check-circle"
            badgeTone="success"
            [loading]="loading()"
          />
          <app-metric-card
            label="Substitutions & Perf"
            [value]="report() ? report()!.activeSubstitutionsCount + ' Subs' : '—'"
            [hint]="report()?.averagePerformanceScore ? 'Avg appraisal score: ' + report()!.averagePerformanceScore : 'No appraisal scores yet'"
            icon="pi pi-star"
            [loading]="loading()"
          />
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Faculty Status Breakdown</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Active, onboarding, on-leave, and sabbatical roster</p>
            </div>
            <app-donut-chart [slices]="statusSlices()" centerLabel="Faculty" ariaLabel="Faculty status chart" />
          </section>

          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Distribution by Department</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Primary academic department headcount</p>
            </div>
            <app-bar-chart [data]="departmentBars()" ariaLabel="Faculty by department" />
          </section>
        </div>

        <app-data-table
          title="Faculty Roster"
          subtitle="Select a faculty member to manage qualifications, employment history, subject/class allocations, timetable, and performance."
          [columns]="columns"
          [rows]="tableRows()"
          [loading]="tableLoading()"
          [lazy]="true"
          [totalRecords]="totalRecords()"
          [pageSize]="query.pageSize"
          searchPlaceholder="Search code, name, email, specialization..."
          emptyTitle="No faculty members found"
          emptyDescription="Onboard a faculty member or bulk import a CSV roster to begin allocations."
          (queryChange)="onTableQueryChange($event)"
        >
          <div table-actions class="flex flex-wrap items-center gap-2">
            <label for="fac-filter-status" class="sr-only">Filter by status</label>
            <p-select
              inputId="fac-filter-status"
              [options]="statusOptions"
              optionLabel="label"
              optionValue="value"
              [(ngModel)]="query.status"
              (ngModelChange)="loadFaculty()"
              [showClear]="true"
              placeholder="All statuses"
              styleClass="w-40 text-xs"
            />
            <label for="fac-filter-dept" class="sr-only">Filter by department</label>
            <p-select
              inputId="fac-filter-dept"
              [options]="departments()"
              optionLabel="name"
              optionValue="id"
              [(ngModel)]="query.departmentId"
              (ngModelChange)="loadFaculty()"
              [showClear]="true"
              placeholder="All departments"
              styleClass="w-44 text-xs"
            />
          </div>

          <ng-template #rowTemplate let-row>
            <tr class="cursor-pointer hover:bg-[var(--surface-hover)] transition-colors" (click)="openProfile(row.id)">
              <td class="font-mono text-xs font-semibold text-[var(--text-brand)]">{{ row.employeeCode }}</td>
              <td>
                <div class="font-medium text-sm text-[var(--text-primary)]">{{ row.fullName }}</div>
                <div class="text-xs text-[var(--text-muted)]">{{ row.email }}</div>
              </td>
              <td>
                <div class="text-xs font-medium">{{ row.designation }} · {{ row.employmentType }}</div>
                <div class="text-[11px] text-[var(--text-secondary)]">{{ row.primaryDepartmentName || 'Unassigned' }}</div>
              </td>
              <td class="text-xs">
                <div>{{ row.allocatedWeeklyHours }} / {{ row.maxWeeklyHours }} hrs/wk</div>
                <div class="text-[11px] text-[var(--text-muted)]">{{ row.assignedSubjectsCount }} subjects · {{ row.assignedClassesCount }} classes</div>
              </td>
              <td>
                <app-status-badge [label]="row.status" [tone]="statusTone(row.status)" />
              </td>
              <td class="text-right">
                <a [routerLink]="['/faculty/profile', row.id]" (click)="$event.stopPropagation()" class="no-underline">
                  <p-button label="360° Profile" icon="pi pi-arrow-right" [text]="true" size="small" />
                </a>
              </td>
            </tr>
          </ng-template>
        </app-data-table>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="createModalOpen" header="Onboard Faculty Member" [modal]="true" [style]="{ width: '44rem', maxWidth: '95vw' }">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <div>
            <label for="fc-fn" class="block text-xs font-medium mb-1">First Name *</label>
            <input id="fc-fn" pInputText [(ngModel)]="createForm.firstName" class="w-full" />
          </div>
          <div>
            <label for="fc-ln" class="block text-xs font-medium mb-1">Last Name *</label>
            <input id="fc-ln" pInputText [(ngModel)]="createForm.lastName" class="w-full" />
          </div>
          <div>
            <label for="fc-em" class="block text-xs font-medium mb-1">Email *</label>
            <input id="fc-em" type="email" pInputText [(ngModel)]="createForm.email" class="w-full" />
          </div>
          <div>
            <label for="fc-ph" class="block text-xs font-medium mb-1">Phone Number *</label>
            <input id="fc-ph" pInputText [(ngModel)]="createForm.phoneNumber" class="w-full" />
          </div>
          <div>
            <label for="fc-dept" class="block text-xs font-medium mb-1">Primary Department</label>
            <p-select inputId="fc-dept" [options]="departments()" optionLabel="name" optionValue="id" [(ngModel)]="createForm.primaryDepartmentId" [showClear]="true" placeholder="Select department" styleClass="w-full" />
          </div>
          <div>
            <label for="fc-desig" class="block text-xs font-medium mb-1">Designation</label>
            <p-select inputId="fc-desig" [options]="designations" [(ngModel)]="createForm.designation" styleClass="w-full" />
          </div>
          <div>
            <label for="fc-type" class="block text-xs font-medium mb-1">Employment Type</label>
            <p-select inputId="fc-type" [options]="employmentTypes" [(ngModel)]="createForm.employmentType" styleClass="w-full" />
          </div>
          <div>
            <label for="fc-hrs" class="block text-xs font-medium mb-1">Max Weekly Hours *</label>
            <input id="fc-hrs" type="number" min="1" max="60" pInputText [(ngModel)]="createForm.maxWeeklyHours" class="w-full" />
          </div>
          <div>
            <label for="fc-join" class="block text-xs font-medium mb-1">Joining Date *</label>
            <input id="fc-join" type="date" pInputText [(ngModel)]="createForm.joiningDate" class="w-full" />
          </div>
          <div>
            <label for="fc-spec" class="block text-xs font-medium mb-1">Specialization</label>
            <input id="fc-spec" pInputText [(ngModel)]="createForm.specialization" class="w-full" placeholder="Distributed Systems, AI..." />
          </div>
          <div class="sm:col-span-2">
            <label for="fc-addr" class="block text-xs font-medium mb-1">Address Line 1 *</label>
            <input id="fc-addr" pInputText [(ngModel)]="createForm.addressLine1" class="w-full" />
          </div>
          <div>
            <label for="fc-city" class="block text-xs font-medium mb-1">City *</label>
            <input id="fc-city" pInputText [(ngModel)]="createForm.city" class="w-full" />
          </div>
          <div>
            <label for="fc-state" class="block text-xs font-medium mb-1">State *</label>
            <input id="fc-state" pInputText [(ngModel)]="createForm.state" class="w-full" />
          </div>
          <div>
            <label for="fc-country" class="block text-xs font-medium mb-1">Country *</label>
            <input id="fc-country" pInputText [(ngModel)]="createForm.country" class="w-full" />
          </div>
          <div class="flex items-center gap-2 pt-4">
            <p-checkbox inputId="fc-active" [binary]="true" [(ngModel)]="createForm.startActive" />
            <label for="fc-active" class="text-xs font-medium cursor-pointer">Activate immediately (skip onboarding queue)</label>
          </div>
        </div>
        <div class="flex justify-end gap-2 mt-5">
          <p-button label="Cancel" severity="secondary" [text]="true" (onClick)="createModalOpen = false" />
          <p-button
            label="Save Faculty"
            icon="pi pi-check"
            [loading]="saving()"
            [disabled]="!createForm.firstName || !createForm.lastName || !createForm.email || !createForm.phoneNumber"
            (onClick)="submitCreate()"
          />
        </div>
      </p-dialog>

      <app-bulk-import-dialog
        [visible]="importOpen()"
        (visibleChange)="importOpen.set($event)"
        title="Bulk Import Faculty Roster (CSV)"
        [columns]="importColumns"
        sampleFileName="faculty-sample.csv"
        [sampleCsvContent]="sampleCsv"
        [importHandler]="importHandler"
        (completed)="loadAll()"
      />
    </div>
  `
})
export class FacultyDirectoryPage implements OnInit {
  private readonly facultyApi = inject(FacultyApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly tableLoading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly importOpen = signal(false);

  protected readonly report = signal<FacultyReport | null>(null);
  protected readonly faculty = signal<FacultyListItem[]>([]);
  protected readonly tableRows = computed(
    () => this.faculty() as unknown as Record<string, unknown>[]
  );
  protected readonly totalRecords = signal(0);
  protected readonly departments = signal<Department[]>([]);

  protected createModalOpen = false;
  protected query: {
    status: FacultyStatus | null;
    departmentId: string | null;
    searchTerm: string;
    sortBy: string;
    sortDirection: 'asc' | 'desc';
    pageNumber: number;
    pageSize: number;
  } = {
    status: null,
    departmentId: null,
    searchTerm: '',
    sortBy: 'createdAt',
    sortDirection: 'desc',
    pageNumber: 1,
    pageSize: 20
  };

  protected createForm: {
    firstName: string;
    lastName: string;
    email: string;
    phoneNumber: string;
    primaryDepartmentId: string | null;
    designation: FacultyDesignation;
    employmentType: EmploymentType;
    maxWeeklyHours: number;
    joiningDate: string;
    specialization: string;
    addressLine1: string;
    city: string;
    state: string;
    country: string;
    startActive: boolean;
  } = {
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    primaryDepartmentId: null,
    designation: 'AssistantProfessor',
    employmentType: 'FullTime',
    maxWeeklyHours: 18,
    joiningDate: new Date().toISOString().slice(0, 10),
    specialization: '',
    addressLine1: '',
    city: '',
    state: '',
    country: 'India',
    startActive: true
  };

  protected readonly columns: DataTableColumn[] = [
    { field: 'employeeCode', header: 'Employee ID', sortable: true, width: '9.5rem' },
    { field: 'firstName', header: 'Faculty Member', sortable: true },
    { field: 'designation', header: 'Role & Department', sortable: false },
    { field: 'workload', header: 'Workload & Allocations', sortable: false },
    { field: 'status', header: 'Status', sortable: false },
    { field: 'actions', header: '', align: 'right', width: '9rem' }
  ];

  protected readonly statusOptions: { label: string; value: FacultyStatus }[] = [
    { label: 'Onboarding', value: 'Onboarding' },
    { label: 'Active', value: 'Active' },
    { label: 'On Leave', value: 'OnLeave' },
    { label: 'Sabbatical', value: 'Sabbatical' },
    { label: 'Suspended', value: 'Suspended' },
    { label: 'Resigned', value: 'Resigned' },
    { label: 'Retired', value: 'Retired' }
  ];

  protected readonly designations: FacultyDesignation[] = [
    'Professor',
    'AssociateProfessor',
    'AssistantProfessor',
    'SeniorLecturer',
    'Lecturer',
    'LabInstructor',
    'DepartmentHead',
    'Dean'
  ];

  protected readonly employmentTypes: EmploymentType[] = [
    'FullTime',
    'PartTime',
    'Visiting',
    'Adjunct',
    'Contract',
    'Emeritus'
  ];

  protected readonly importColumns = [
    'FirstName',
    'LastName',
    'Email',
    'PhoneNumber',
    'DepartmentCode',
    'Designation',
    'EmploymentType',
    'MaxWeeklyHours',
    'Specialization'
  ];

  protected readonly sampleCsv =
    'FirstName,LastName,Email,PhoneNumber,DepartmentCode,Designation,EmploymentType,MaxWeeklyHours,Specialization\nGrace,Hopper,grace.hopper@college.edu,555-0199,CSE,Professor,FullTime,16,Compilers\n';

  protected readonly importHandler = (file: File) =>
    this.facultyApi.bulkImportFaculty(this.context.selectedCollegeId(), file);

  protected readonly statusSlices = computed<ChartSlice[]>(() => {
    const colors: Record<FacultyStatus, string> = {
      Onboarding: '#3b82f6',
      Active: '#10b981',
      OnLeave: '#f59e0b',
      Sabbatical: '#8b5cf6',
      Suspended: '#ef4444',
      Resigned: '#64748b',
      Retired: '#94a3b8'
    };
    return (this.report()?.byStatus ?? []).map((s) => ({
      label: s.label,
      count: s.count,
      colorToken: colors[s.status] ?? '#64748b'
    }));
  });

  protected readonly departmentBars = computed<BarDatum[]>(() =>
    (this.report()?.byDepartment ?? []).map((d) => ({
      label: d.departmentName,
      value: d.count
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
      const [rep, depts] = await Promise.all([
        firstValueFrom(this.facultyApi.getReport(collegeId)),
        firstValueFrom(this.adminApi.getDepartments({ collegeId, pageNumber: 1, pageSize: 100 }))
      ]);
      this.report.set(rep);
      this.departments.set(depts.items);
      await this.loadFaculty();
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async loadFaculty(): Promise<void> {
    this.tableLoading.set(true);
    try {
      const res = await firstValueFrom(
        this.facultyApi.getFaculty({
          collegeId: this.context.selectedCollegeId(),
          status: this.query.status,
          departmentId: this.query.departmentId,
          searchTerm: this.query.searchTerm,
          sortBy: this.query.sortBy,
          sortDirection: this.query.sortDirection,
          pageNumber: this.query.pageNumber,
          pageSize: this.query.pageSize
        })
      );
      this.faculty.set(res.items);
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
    void this.loadFaculty();
  }

  openCreateModal(): void {
    this.createForm = {
      firstName: '',
      lastName: '',
      email: '',
      phoneNumber: '',
      primaryDepartmentId: this.departments()[0]?.id ?? null,
      designation: 'AssistantProfessor',
      employmentType: 'FullTime',
      maxWeeklyHours: 18,
      joiningDate: new Date().toISOString().slice(0, 10),
      specialization: '',
      addressLine1: '',
      city: '',
      state: '',
      country: 'India',
      startActive: true
    };
    this.createModalOpen = true;
  }

  async submitCreate(): Promise<void> {
    this.saving.set(true);
    try {
      const created = await firstValueFrom(
        this.facultyApi.createFaculty({
          collegeId: this.context.selectedCollegeId(),
          firstName: this.createForm.firstName,
          lastName: this.createForm.lastName,
          email: this.createForm.email,
          phoneNumber: this.createForm.phoneNumber,
          addressLine1: this.createForm.addressLine1 || 'Faculty Quarters',
          city: this.createForm.city || 'Bengaluru',
          state: this.createForm.state || 'KA',
          country: this.createForm.country || 'India',
          primaryDepartmentId: this.createForm.primaryDepartmentId,
          designation: this.createForm.designation,
          employmentType: this.createForm.employmentType,
          specialization: this.createForm.specialization || null,
          joiningDate: this.createForm.joiningDate,
          maxWeeklyHours: Number(this.createForm.maxWeeklyHours),
          startActive: this.createForm.startActive
        })
      );
      this.createModalOpen = false;
      this.toast.success('Faculty onboarded', `${created.fullName} (${created.employeeCode})`);
      await this.loadAll();
    } catch (err) {
      this.toast.error('Failed to onboard faculty', parseApiError(err).detail);
    } finally {
      this.saving.set(false);
    }
  }

  async exportFaculty(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.facultyApi.exportFaculty(this.context.selectedCollegeId(), this.query.searchTerm)
      );
      this.adminApi.downloadBlob(blob, 'faculty-directory.xlsx');
    } catch (err) {
      this.toast.error('Export failed', parseApiError(err).detail);
    }
  }

  openProfile(id: string): void {
    void this.router.navigate(['/faculty/profile', id]);
  }

  statusTone(status: FacultyStatus): BadgeTone {
    switch (status) {
      case 'Active': return 'success';
      case 'Onboarding': return 'info';
      case 'OnLeave':
      case 'Sabbatical': return 'warning';
      case 'Suspended':
      case 'Resigned': return 'danger';
      case 'Retired': return 'neutral';
    }
  }
}
