import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TooltipModule } from 'primeng/tooltip';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeListItem, CollegeStatus } from '@core/saas/saas.models';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-colleges-directory-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    DatePipe,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TooltipModule,
    PageHeaderComponent,
    DataTableComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Multi-Tenant Institutions"
        title="College Directory"
        subtitle="Browse registered colleges, review onboarding progress, approve applications, and manage tenant lifecycle states."
      >
        <p-button
          label="SaaS Dashboard"
          icon="pi pi-chart-bar"
          severity="secondary"
          [outlined]="true"
          size="small"
          routerLink="/saas/dashboard"
        />
        @if (canCreate()) {
          <p-button
            label="Onboard College"
            icon="pi pi-plus"
            size="small"
            routerLink="/saas/onboarding"
          />
        }
      </app-page-header>

      <app-data-table
        title="Registered College Tenants"
        subtitle="Server-side pagination, status filtering, and lifecycle actions"
        [columns]="columns"
        [rows]="tableRows()"
        [lazy]="true"
        [totalRecords]="total()"
        [pageSize]="query().pageSize"
        [loading]="loading()"
        [error]="error()"
        searchPlaceholder="Search by name, code, slug, or city..."
        (queryChange)="onQueryChange($event)"
      >
        <div table-actions class="flex items-center gap-2">
          <label for="statusFilter" class="text-xs text-[var(--text-secondary)]">Status:</label>
          <p-select
            inputId="statusFilter"
            [options]="statusOptions"
            optionLabel="label"
            optionValue="value"
            [ngModel]="statusFilter()"
            (ngModelChange)="onStatusChange($event)"
            styleClass="w-44 text-xs"
          />
        </div>

        <ng-template #rowTemplate let-college>
          <td class="py-3">
            <div class="flex items-center gap-3 min-w-0">
              <span
                class="w-9 h-9 rounded-lg flex items-center justify-center text-white text-xs font-semibold shrink-0"
                [style.background]="college.primaryColor"
              >
                {{ college.code.slice(0, 3) }}
              </span>
              <div class="min-w-0">
                <a
                  [routerLink]="['/saas/colleges', college.id]"
                  class="text-sm font-semibold text-[var(--text-primary)] hover:text-[var(--text-brand)] no-underline block truncate"
                >
                  {{ college.name }}
                </a>
                <div class="text-xs text-[var(--text-muted)] font-mono-code truncate">
                  {{ college.code }} · {{ college.slug }}
                </div>
              </div>
            </div>
          </td>
          <td class="py-3">
            <app-status-badge [label]="college.status" [tone]="statusTone(college.status)" />
            <div class="text-[11px] text-[var(--text-muted)] mt-1">Step {{ college.onboardingStep }} / 5</div>
          </td>
          <td class="py-3 text-xs">
            <div class="font-medium text-[var(--text-primary)]">{{ college.subscriptionPlanName || 'Unassigned' }}</div>
            @if (college.subscriptionStatus) {
              <div class="text-[var(--text-muted)]">{{ college.subscriptionStatus }}</div>
            }
          </td>
          <td class="py-3 text-xs font-mono-code text-[var(--text-secondary)]">
            {{ college.campusCount }} campuses · {{ college.activeUserCount }} users
          </td>
          <td class="py-3 text-xs text-[var(--text-secondary)]">
            {{ college.createdAtUtc | date: 'mediumDate' }}
          </td>
          <td class="py-3 text-right">
            <div class="inline-flex items-center gap-1 justify-end">
              <p-button
                icon="pi pi-arrow-right"
                size="small"
                severity="secondary"
                [text]="true"
                pTooltip="Manage College"
                ariaLabel="Manage College"
                (onClick)="openDetail(college.id)"
              />
              @if (canApprove() && college.status === 'PendingApproval') {
                <p-button
                  icon="pi pi-check"
                  size="small"
                  severity="success"
                  [text]="true"
                  pTooltip="Approve"
                  ariaLabel="Approve College"
                  (onClick)="approve(college)"
                />
                <p-button
                  icon="pi pi-times"
                  size="small"
                  severity="danger"
                  [text]="true"
                  pTooltip="Reject"
                  ariaLabel="Reject College"
                  (onClick)="openReasonDialog('reject', college)"
                />
              }
              @if (canManageStatus() && college.status === 'Active') {
                <p-button
                  icon="pi pi-ban"
                  size="small"
                  severity="warn"
                  [text]="true"
                  pTooltip="Suspend Tenant"
                  ariaLabel="Suspend Tenant"
                  (onClick)="openReasonDialog('suspend', college)"
                />
              }
              @if (canManageStatus() && (college.status === 'Suspended' || college.status === 'Inactive')) {
                <p-button
                  icon="pi pi-play"
                  size="small"
                  severity="success"
                  [text]="true"
                  pTooltip="Resume / Activate"
                  ariaLabel="Resume or Activate Tenant"
                  (onClick)="resumeOrActivate(college)"
                />
              }
            </div>
          </td>
        </ng-template>
      </app-data-table>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true"
        [header]="reasonMode() === 'reject' ? 'Reject College Registration' : 'Suspend College Tenant'"
        [visible]="reasonDialogOpen()"
        (visibleChange)="reasonDialogOpen.set($event)"
        [modal]="true"
        [style]="{ width: '440px', maxWidth: '94vw' }"
      >
        <div class="space-y-4 pt-2">
          <p class="text-xs text-[var(--text-secondary)] m-0">
            Provide an auditable administrative reason for
            <strong>{{ selectedCollege()?.name }}</strong>.
          </p>
          <div>
            <label for="reasonInput" class="block text-xs font-medium text-[var(--text-primary)] mb-1">Reason *</label>
            <input
              id="reasonInput"
              type="text"
              pInputText
              class="w-full"
              [ngModel]="reasonText()"
              (ngModelChange)="reasonText.set($event)"
              placeholder="Minimum 5 characters..."
            />
          </div>
          <div class="flex justify-end gap-2">
            <p-button
              type="button"
              label="Cancel"
              severity="secondary"
              [outlined]="true"
              size="small"
              (onClick)="reasonDialogOpen.set(false)"
            />
            <p-button
              type="button"
              [label]="reasonMode() === 'reject' ? 'Confirm Reject' : 'Confirm Suspend'"
              severity="danger"
              size="small"
              [disabled]="reasonText().trim().length < 5"
              [loading]="acting()"
              (onClick)="submitReason()"
            />
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class CollegesDirectoryPageComponent implements OnInit {
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly confirm = inject(ConfirmationService);
  private readonly messages = inject(MessageService);

  protected readonly columns: DataTableColumn[] = [
    { field: 'name', header: 'Institution', sortable: true },
    { field: 'status', header: 'Lifecycle', sortable: true },
    { field: 'plan', header: 'Subscription' },
    { field: 'usage', header: 'Footprint' },
    { field: 'createdatutc', header: 'Created', sortable: true },
    { field: 'actions', header: 'Actions', align: 'right' }
  ];

  protected readonly statusOptions: { label: string; value: CollegeStatus | null }[] = [
    { label: 'All Statuses', value: null },
    { label: 'Pending Approval', value: 'PendingApproval' },
    { label: 'Onboarding', value: 'Onboarding' },
    { label: 'Active', value: 'Active' },
    { label: 'Inactive', value: 'Inactive' },
    { label: 'Suspended', value: 'Suspended' },
    { label: 'Rejected', value: 'Rejected' }
  ];

  protected readonly rows = signal<CollegeListItem[]>([]);
  protected readonly tableRows = computed(() => this.rows() as unknown as Record<string, unknown>[]);
  protected readonly total = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly statusFilter = signal<CollegeStatus | null>(null);
  protected readonly query = signal<DataTableQueryChange>({
    pageNumber: 1,
    pageSize: 10,
    searchTerm: '',
    sortBy: 'createdatutc',
    sortDirection: 'desc'
  });

  protected readonly reasonDialogOpen = signal(false);
  protected readonly reasonMode = signal<'reject' | 'suspend'>('suspend');
  protected readonly selectedCollege = signal<CollegeListItem | null>(null);
  protected readonly reasonText = signal('');
  protected readonly acting = signal(false);

  protected readonly canCreate = computed(() => this.auth.hasPermission('colleges.create'));
  protected readonly canApprove = computed(() => this.auth.hasPermission('colleges.approve'));
  protected readonly canManageStatus = computed(() => this.auth.hasPermission('colleges.manage_status'));

  ngOnInit(): void {
    this.load();
  }

  onQueryChange(q: DataTableQueryChange): void {
    this.query.set(q);
    this.load();
  }

  onStatusChange(status: CollegeStatus | null): void {
    this.statusFilter.set(status);
    this.query.update((q) => ({ ...q, pageNumber: 1 }));
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    const q = this.query();
    this.saasApi
      .getColleges({
        pageNumber: q.pageNumber,
        pageSize: q.pageSize,
        searchTerm: q.searchTerm,
        status: this.statusFilter(),
        sortBy: q.sortBy,
        sortDirection: q.sortDirection
      })
      .subscribe({
        next: (res) => {
          this.rows.set(res.items);
          this.total.set(res.totalCount);
          this.loading.set(false);
        },
        error: (err) => {
          this.error.set(parseApiError(err));
          this.loading.set(false);
        }
      });
  }

  openDetail(id: string): void {
    void this.router.navigate(['/saas/colleges', id]);
  }

  approve(college: CollegeListItem): void {
    this.confirm.confirm({
      header: 'Approve College',
      message: `Approve and activate ${college.name}?`,
      accept: () => {
        this.saasApi.approveCollege(college.id, true).subscribe({
          next: () => {
            this.messages.add({ severity: 'success', summary: 'Approved', detail: `${college.name} activated.` });
            this.load();
          },
          error: (err) => this.messages.add({ severity: 'error', summary: 'Error', detail: parseApiError(err).detail })
        });
      }
    });
  }

  resumeOrActivate(college: CollegeListItem): void {
    const req = college.status === 'Suspended'
      ? this.saasApi.resumeCollege(college.id)
      : this.saasApi.activateCollege(college.id);

    req.subscribe({
      next: () => {
        this.messages.add({ severity: 'success', summary: 'Updated', detail: `${college.name} is active again.` });
        this.load();
      },
      error: (err) => this.messages.add({ severity: 'error', summary: 'Error', detail: parseApiError(err).detail })
    });
  }

  openReasonDialog(mode: 'reject' | 'suspend', college: CollegeListItem): void {
    this.reasonMode.set(mode);
    this.selectedCollege.set(college);
    this.reasonText.set('');
    this.reasonDialogOpen.set(true);
  }

  submitReason(): void {
    const college = this.selectedCollege();
    if (!college) return;
    this.acting.set(true);

    const obs =
      this.reasonMode() === 'reject'
        ? this.saasApi.rejectCollege(college.id, this.reasonText().trim())
        : this.saasApi.suspendCollege(college.id, this.reasonText().trim());

    obs.subscribe({
      next: () => {
        this.acting.set(false);
        this.reasonDialogOpen.set(false);
        this.messages.add({
          severity: 'warn',
          summary: this.reasonMode() === 'reject' ? 'Registration Rejected' : 'Tenant Suspended',
          detail: `${college.name} updated and active sessions revoked.`
        });
        this.load();
      },
      error: (err) => {
        this.acting.set(false);
        this.messages.add({ severity: 'error', summary: 'Action Failed', detail: parseApiError(err).detail });
      }
    });
  }

  statusTone(status: CollegeStatus): BadgeTone {
    switch (status) {
      case 'Active':
        return 'success';
      case 'Onboarding':
        return 'info';
      case 'PendingApproval':
        return 'warning';
      case 'Suspended':
      case 'Rejected':
        return 'danger';
      default:
        return 'neutral';
    }
  }
}
