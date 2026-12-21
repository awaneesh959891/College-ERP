import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { RoleScope, RoleSummary } from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { IamApiService } from '@core/auth/iam-api.service';
import { ApiError } from '@core/models/api-error.model';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { NotificationService } from '@core/services/notification.service';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-roles-page',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    PageHeaderComponent,
    DataTableComponent,
    FormFieldComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Identity & Access"
        title="Role Management"
        subtitle="Manage built-in institutional roles and custom tenant-scoped roles."
      >
        <a routerLink="/iam/permissions" class="no-underline">
          <p-button label="Permission Matrix" icon="pi pi-table" size="small" severity="secondary" [outlined]="true" />
        </a>
        @if (canCreate()) {
          <p-button label="Create Custom Role" icon="pi pi-plus" size="small" (onClick)="openCreateDialog()" />
        }
      </app-page-header>

      <app-data-table
        title="Roles Directory"
        subtitle="System roles are protected; custom roles can be edited, deleted, and tailored via the Permission Matrix."
        [columns]="columns"
        [rows]="roleRows()"
        [lazy]="true"
        [totalRecords]="totalRecords()"
        [pageSize]="20"
        [loading]="loading()"
        [error]="error()"
        searchPlaceholder="Search roles..."
        (queryChange)="loadRoles($event)"
        (retry)="reload()"
      >
        <ng-template #rowTemplate let-role>
          <td class="py-3">
            <div class="text-sm font-medium text-[var(--text-primary)]">{{ role.name }}</div>
            <div class="text-xs text-[var(--text-muted)]">{{ role.description }}</div>
          </td>
          <td class="py-3">
            <app-status-badge
              [label]="role.scope"
              [tone]="role.scope === 'Platform' ? 'info' : 'neutral'"
            />
          </td>
          <td class="py-3">
            <app-status-badge
              [label]="role.isSystemRole ? 'System' : 'Custom'"
              [tone]="role.isSystemRole ? 'neutral' : 'success'"
              [dot]="false"
            />
          </td>
          <td class="py-3 text-sm font-mono-code text-[var(--text-primary)]">{{ role.permissionCount }}</td>
          <td class="py-3 text-sm font-mono-code text-[var(--text-primary)]">{{ role.userCount }}</td>
          <td class="py-3 text-xs text-[var(--text-secondary)]">{{ role.createdAtUtc | date: 'mediumDate' }}</td>
          <td class="py-3 text-right">
            <div class="inline-flex items-center gap-1">
              <a [routerLink]="['/iam/permissions']" [queryParams]="{ roleId: role.id }" class="no-underline">
                <p-button label="Permissions" icon="pi pi-sliders-h" size="small" [text]="true" />
              </a>
              @if (!role.isSystemRole && canUpdate()) {
                <p-button icon="pi pi-pencil" size="small" [text]="true" ariaLabel="Edit role" (onClick)="openEditDialog(role)" />
              }
              @if (!role.isSystemRole && canDelete()) {
                <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" ariaLabel="Delete role" (onClick)="deleteRole(role)" />
              }
            </div>
          </td>
        </ng-template>
      </app-data-table>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true"
        [(visible)]="dialogOpen"
        [modal]="true"
        [header]="editingRole() ? 'Edit Custom Role' : 'Create Custom Role'"
        [style]="{ width: 'min(94vw, 480px)' }"
      >
        <form [formGroup]="form" (ngSubmit)="saveRole()" class="space-y-4 pt-2">
          @if (dialogError()) {
            <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
              {{ dialogError()!.detail }}
            </div>
          }

          <app-form-field label="Role Name" fieldId="roleName" [required]="true" [control]="form.controls.name">
            <input id="roleName" type="text" pInputText formControlName="name" class="w-full" placeholder="Examination Coordinator" />
          </app-form-field>

          <app-form-field label="Description" fieldId="roleDesc" [required]="true" [control]="form.controls.description">
            <input id="roleDesc" type="text" pInputText formControlName="description" class="w-full" placeholder="Manages semester exams and hall allocations." />
          </app-form-field>

          @if (!editingRole() && isPlatformUser()) {
            <app-form-field label="Role Scope" fieldId="roleScope" [required]="true" [control]="form.controls.scope">
              <p-select inputId="roleScope" formControlName="scope" [options]="scopeOptions" styleClass="w-full" />
            </app-form-field>
          }

          <div class="flex justify-end gap-2 pt-2">
            <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="dialogOpen.set(false)" />
            <p-button type="submit" [label]="editingRole() ? 'Save Changes' : 'Create Role'" size="small" [loading]="saving()" />
          </div>
        </form>
      </p-dialog>
    </div>
  `
})
export class RolesPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly iamApi = inject(IamApiService);
  private readonly auth = inject(AuthService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly roles = signal<RoleSummary[]>([]);
  protected readonly totalRecords = signal(0);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly dialogOpen = signal(false);
  protected readonly dialogError = signal<ApiError | null>(null);
  protected readonly editingRole = signal<RoleSummary | null>(null);

  protected readonly roleRows = computed(() => this.roles() as unknown as Record<string, unknown>[]);
  protected readonly canCreate = computed(() => this.auth.hasPermission('roles.create'));
  protected readonly canUpdate = computed(() => this.auth.hasPermission('roles.update'));
  protected readonly canDelete = computed(() => this.auth.hasPermission('roles.delete'));
  protected readonly isPlatformUser = computed(() => !this.auth.user()?.tenantId);

  protected readonly scopeOptions: RoleScope[] = ['Tenant', 'Platform'];

  private lastQuery: DataTableQueryChange = {
    pageNumber: 1,
    pageSize: 20,
    searchTerm: '',
    sortDirection: 'asc'
  };

  protected readonly columns: DataTableColumn[] = [
    { field: 'name', header: 'Role', sortable: true },
    { field: 'scope', header: 'Scope', sortable: true },
    { field: 'isSystemRole', header: 'Type' },
    { field: 'permissionCount', header: 'Permissions' },
    { field: 'userCount', header: 'Users' },
    { field: 'createdAtUtc', header: 'Created', sortable: true },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    description: ['', [Validators.required, Validators.maxLength(256)]],
    scope: ['Tenant' as RoleScope]
  });

  ngOnInit(): void {
    this.loadRoles(this.lastQuery);
  }

  protected loadRoles(query: DataTableQueryChange): void {
    this.lastQuery = query;
    this.loading.set(true);
    this.error.set(null);

    this.iamApi.getRoles(query).subscribe({
      next: (res) => {
        this.roles.set(res.items);
        this.totalRecords.set(res.totalCount);
        this.loading.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      }
    });
  }

  protected reload(): void {
    this.loadRoles(this.lastQuery);
  }

  protected openCreateDialog(): void {
    this.editingRole.set(null);
    this.dialogError.set(null);
    this.form.reset({ name: '', description: '', scope: 'Tenant' });
    this.dialogOpen.set(true);
  }

  protected openEditDialog(role: RoleSummary): void {
    this.editingRole.set(role);
    this.dialogError.set(null);
    this.form.patchValue({
      name: role.name,
      description: role.description,
      scope: role.scope
    });
    this.dialogOpen.set(true);
  }

  protected saveRole(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    this.saving.set(true);
    this.dialogError.set(null);
    const val = this.form.getRawValue();
    const editing = this.editingRole();

    const obs = editing
      ? this.iamApi.updateRole(editing.id, { name: val.name, description: val.description })
      : this.iamApi.createRole({ name: val.name, description: val.description, scope: val.scope });

    obs.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogOpen.set(false);
        this.notifications.success(editing ? 'Role Updated' : 'Role Created', `Saved role "${val.name}".`);
        this.reload();
      },
      error: (err: ApiError) => {
        this.dialogError.set(err);
        this.saving.set(false);
      }
    });
  }

  protected async deleteRole(role: RoleSummary): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Delete Custom Role',
      message: `Delete "${role.name}"? This cannot be undone.`,
      severity: 'danger',
      acceptLabel: 'Delete'
    });
    if (!confirmed) return;

    this.iamApi.deleteRole(role.id).subscribe({
      next: () => {
        this.notifications.success('Role Deleted', `Removed "${role.name}".`);
        this.reload();
      }
    });
  }
}
