import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { MultiSelectModule } from 'primeng/multiselect';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import {
  LoginHistoryEntry,
  RoleSummary,
  UserInvitation,
  UserListItem
} from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { IamApiService } from '@core/auth/iam-api.service';
import { ApiError } from '@core/models/api-error.model';
import { AuditLog } from '@core/models/system-status.model';
import { ConfirmDialogService } from '@core/services/confirm-dialog.service';
import { NotificationService } from '@core/services/notification.service';
import { DataTableColumn, DataTableComponent, DataTableQueryChange } from '@shared/ui/data-table/data-table.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-users-page',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    MultiSelectModule,
    SelectModule,
    TabsModule,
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
        title="User Management & Security Audits"
        subtitle="Invite users, assign tenant-scoped roles, manage account lockouts, revoke sessions, and audit sign-in telemetry."
      >
        @if (canInvite()) {
          <p-button label="Invite User" icon="pi pi-user-plus" size="small" (onClick)="openInviteDialog()" />
        }
      </app-page-header>

      <p-tabs value="0">
        <p-tablist>
          <p-tab value="0">Users Directory</p-tab>
          <p-tab value="1">Invitations</p-tab>
          @if (canViewLoginHistory()) {
            <p-tab value="2">Login History</p-tab>
          }
          @if (canViewAuditLogs()) {
            <p-tab value="3">Security Audit Logs</p-tab>
          }
        </p-tablist>

        <p-tabpanels>
          <p-tabpanel value="0">
            <div class="pt-2 space-y-4">
              <app-data-table
                title="Users"
                subtitle="Tenant-isolated user accounts with role & lockout management"
                [columns]="userColumns"
                [rows]="userRows()"
                [lazy]="true"
                [totalRecords]="usersTotal()"
                [pageSize]="20"
                [loading]="loadingUsers()"
                [error]="usersError()"
                searchPlaceholder="Search by name, email, or title..."
                (queryChange)="loadUsers($event)"
                (retry)="reloadUsers()"
              >
                <div table-actions class="flex items-center gap-2">
                  <p-select
                    [options]="roles()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="All Roles"
                    [showClear]="true"
                    [ngModel]="filterRoleId()"
                    (ngModelChange)="onRoleFilterChange($event)"
                    styleClass="w-44"
                  />
                </div>

                <ng-template #rowTemplate let-user>
                  <td class="py-3">
                    <div class="text-sm font-medium text-[var(--text-primary)]">{{ user.displayName }}</div>
                    <div class="text-xs text-[var(--text-secondary)]">{{ user.email }}</div>
                  </td>
                  <td class="py-3">
                    <div class="flex flex-wrap gap-1">
                      @for (role of user.roles; track role) {
                        <app-status-badge [label]="role" tone="info" [dot]="false" />
                      }
                    </div>
                  </td>
                  <td class="py-3">
                    <div class="flex flex-wrap gap-1">
                      <app-status-badge
                        [label]="user.isLockedOut ? 'Locked' : user.isActive ? 'Active' : 'Inactive'"
                        [tone]="user.isLockedOut ? 'danger' : user.isActive ? 'success' : 'neutral'"
                      />
                      @if (user.mfaEnabled) {
                        <app-status-badge label="MFA" tone="info" [dot]="false" />
                      }
                    </div>
                  </td>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">
                    {{ user.lastLoginAtUtc ? (user.lastLoginAtUtc | date: 'short') : 'Never' }}
                  </td>
                  <td class="py-3 text-right">
                    <div class="inline-flex items-center gap-1">
                      @if (canUpdateUsers() || canManageRoles()) {
                        <p-button icon="pi pi-user-edit" size="small" [text]="true" ariaLabel="Edit user and roles" (onClick)="openEditUser(user)" />
                      }
                      @if (canManageStatus()) {
                        <p-button
                          [icon]="user.isLockedOut ? 'pi pi-lock-open' : 'pi pi-lock'"
                          size="small"
                          [severity]="user.isLockedOut ? 'success' : 'warn'"
                          [text]="true"
                          [ariaLabel]="user.isLockedOut ? 'Unlock user' : 'Lock user'"
                          (onClick)="toggleLockout(user)"
                        />
                      }
                      @if (canRevokeAllSessions()) {
                        <p-button icon="pi pi-sign-out" size="small" severity="danger" [text]="true" ariaLabel="Revoke user sessions" (onClick)="revokeSessions(user)" />
                      }
                    </div>
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          <p-tabpanel value="1">
            <div class="pt-2">
              <app-data-table
                title="User Invitations"
                subtitle="Registration invitations issued to institutional and platform personnel"
                [columns]="invitationColumns"
                [rows]="invitationRows()"
                [lazy]="true"
                [totalRecords]="invitationsTotal()"
                [pageSize]="20"
                [loading]="loadingInvitations()"
                searchPlaceholder="Search invitations..."
                (queryChange)="loadInvitations($event)"
              >
                <ng-template #rowTemplate let-inv>
                  <td class="py-3">
                    <div class="text-sm font-medium text-[var(--text-primary)]">{{ inv.firstName }} {{ inv.lastName }}</div>
                    <div class="text-xs text-[var(--text-secondary)]">{{ inv.email }}</div>
                  </td>
                  <td class="py-3 text-sm text-[var(--text-primary)]">{{ inv.roleName }}</td>
                  <td class="py-3">
                    <app-status-badge
                      [label]="inv.status"
                      [tone]="inv.status === 'Accepted' ? 'success' : inv.status === 'Pending' ? 'info' : 'neutral'"
                    />
                  </td>
                  <td class="py-3 text-xs text-[var(--text-secondary)]">{{ inv.expiresAtUtc | date: 'short' }}</td>
                  <td class="py-3 text-right">
                    @if (inv.status === 'Pending' && canInvite()) {
                      <p-button label="Revoke" icon="pi pi-times" size="small" severity="danger" [text]="true" (onClick)="revokeInvitation(inv)" />
                    }
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          </p-tabpanel>

          @if (canViewLoginHistory()) {
            <p-tabpanel value="2">
              <div class="pt-2 space-y-4">
                <app-data-table
                  title="Authentication Login History"
                  subtitle="Real-time login attempts, IP metadata, and suspicious activity detection"
                  [columns]="loginHistoryColumns"
                  [rows]="loginHistoryRows()"
                  [lazy]="true"
                  [totalRecords]="loginHistoryTotal()"
                  [pageSize]="20"
                  [loading]="loadingHistory()"
                  searchPlaceholder="Filter by email or IP..."
                  (queryChange)="loadLoginHistory($event)"
                >
                  <div table-actions>
                    <div class="flex items-center gap-2 text-xs text-[var(--text-secondary)]">
                      <p-checkbox inputId="suspiciousOnly" [binary]="true" [ngModel]="suspiciousOnly()" (ngModelChange)="toggleSuspiciousFilter($event)" />
                      <label for="suspiciousOnly" class="cursor-pointer">Suspicious only</label>
                    </div>
                  </div>

                  <ng-template #rowTemplate let-entry>
                    <td class="py-3 text-xs text-[var(--text-secondary)]">{{ entry.occurredAtUtc | date: 'short' }}</td>
                    <td class="py-3 text-sm font-medium text-[var(--text-primary)]">{{ entry.email }}</td>
                    <td class="py-3">
                      <app-status-badge
                        [label]="entry.succeeded ? 'Success' : 'Failed'"
                        [tone]="entry.succeeded ? 'success' : 'danger'"
                      />
                    </td>
                    <td class="py-3 text-xs font-mono-code text-[var(--text-secondary)]">{{ entry.ipAddress }}</td>
                    <td class="py-3 text-xs">
                      @if (entry.isSuspicious) {
                        <app-status-badge [label]="entry.suspiciousReason || 'Suspicious'" tone="warning" />
                      } @else {
                        <span class="text-[var(--text-secondary)]">{{ entry.failureReason || 'Normal' }}</span>
                      }
                    </td>
                  </ng-template>
                </app-data-table>
              </div>
            </p-tabpanel>
          }

          @if (canViewAuditLogs()) {
            <p-tabpanel value="3">
              <div class="pt-2">
                <app-data-table
                  title="Immutable Security Audit Trail"
                  subtitle="All IAM mutations, role changes, lockouts, and authentication events"
                  [columns]="auditColumns"
                  [rows]="auditRows()"
                  [lazy]="true"
                  [totalRecords]="auditTotal()"
                  [pageSize]="20"
                  [loading]="loadingAudits()"
                  searchPlaceholder="Search action, actor, or correlation ID..."
                  (queryChange)="loadAuditLogs($event)"
                >
                  <ng-template #rowTemplate let-log>
                    <td class="py-3 text-xs text-[var(--text-secondary)]">{{ log.occurredAtUtc | date: 'short' }}</td>
                    <td class="py-3 text-xs font-mono-code font-semibold text-[var(--text-brand)]">{{ log.action }}</td>
                    <td class="py-3 text-sm text-[var(--text-primary)]">{{ log.actorId }}</td>
                    <td class="py-3 text-xs text-[var(--text-secondary)]">{{ log.entityName }} ({{ log.entityId }})</td>
                    <td class="py-3 text-xs font-mono-code text-[var(--text-muted)]">{{ log.correlationId || '—' }}</td>
                  </ng-template>
                </app-data-table>
              </div>
            </p-tabpanel>
          }
        </p-tabpanels>
      </p-tabs>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="inviteDialogOpen" [modal]="true" header="Invite User" [style]="{ width: 'min(94vw, 480px)' }">
        <form [formGroup]="inviteForm" (ngSubmit)="submitInvite()" class="space-y-4 pt-2">
          @if (dialogError()) {
            <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
              {{ dialogError()!.detail }}
            </div>
          }

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <app-form-field label="First Name" fieldId="invUFirst" [required]="true" [control]="inviteForm.controls.firstName">
              <input id="invUFirst" type="text" pInputText formControlName="firstName" class="w-full" />
            </app-form-field>
            <app-form-field label="Last Name" fieldId="invULast" [required]="true" [control]="inviteForm.controls.lastName">
              <input id="invULast" type="text" pInputText formControlName="lastName" class="w-full" />
            </app-form-field>
          </div>

          <app-form-field label="Email Address" fieldId="invUEmail" [required]="true" [control]="inviteForm.controls.email">
            <input id="invUEmail" type="email" pInputText formControlName="email" class="w-full" placeholder="faculty@college.edu" />
          </app-form-field>

          <app-form-field label="Initial Role" fieldId="invURole" [required]="true" [control]="inviteForm.controls.roleId">
            <p-select
              inputId="invURole"
              formControlName="roleId"
              [options]="roles()"
              optionLabel="name"
              optionValue="id"
              placeholder="Select a role..."
              styleClass="w-full"
            />
          </app-form-field>

          <div class="flex justify-end gap-2 pt-2">
            <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="inviteDialogOpen.set(false)" />
            <p-button type="submit" label="Send Invitation" icon="pi pi-send" size="small" [loading]="saving()" />
          </div>
        </form>
      </p-dialog>

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [(visible)]="editDialogOpen" [modal]="true" header="Edit User & Role Assignments" [style]="{ width: 'min(94vw, 520px)' }">
        <form [formGroup]="editForm" (ngSubmit)="submitEditUser()" class="space-y-4 pt-2">
          @if (dialogError()) {
            <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
              {{ dialogError()!.detail }}
            </div>
          }

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <app-form-field label="First Name" fieldId="edUFirst" [required]="true" [control]="editForm.controls.firstName">
              <input id="edUFirst" type="text" pInputText formControlName="firstName" class="w-full" />
            </app-form-field>
            <app-form-field label="Last Name" fieldId="edULast" [required]="true" [control]="editForm.controls.lastName">
              <input id="edULast" type="text" pInputText formControlName="lastName" class="w-full" />
            </app-form-field>
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <app-form-field label="Phone" fieldId="edUPhone" [control]="editForm.controls.phoneNumber">
              <input id="edUPhone" type="text" pInputText formControlName="phoneNumber" class="w-full" />
            </app-form-field>
            <app-form-field label="Job Title" fieldId="edUTitle" [control]="editForm.controls.jobTitle">
              <input id="edUTitle" type="text" pInputText formControlName="jobTitle" class="w-full" />
            </app-form-field>
          </div>

          <div class="flex items-center gap-2 text-xs text-[var(--text-primary)]">
            <p-checkbox formControlName="isActive" [binary]="true" inputId="edUActive" />
            <label for="edUActive" class="cursor-pointer">Account Active</label>
          </div>

          @if (canManageRoles()) {
            <app-form-field label="Assigned Roles" fieldId="edURoles" [required]="true" [control]="editForm.controls.roleIds">
              <p-multiselect
                inputId="edURoles"
                formControlName="roleIds"
                [options]="roles()"
                optionLabel="name"
                optionValue="id"
                display="chip"
                styleClass="w-full"
              />
            </app-form-field>
          }

          <div class="flex justify-end gap-2 pt-2">
            <p-button type="button" label="Cancel" severity="secondary" [outlined]="true" size="small" (onClick)="editDialogOpen.set(false)" />
            <p-button type="submit" label="Save Changes" icon="pi pi-check" size="small" [loading]="saving()" />
          </div>
        </form>
      </p-dialog>
    </div>
  `
})
export class UsersPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly iamApi = inject(IamApiService);
  private readonly auth = inject(AuthService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly notifications = inject(NotificationService);

  protected readonly roles = signal<RoleSummary[]>([]);
  protected readonly users = signal<UserListItem[]>([]);
  protected readonly usersTotal = signal(0);
  protected readonly loadingUsers = signal(true);
  protected readonly usersError = signal<ApiError | null>(null);
  protected readonly filterRoleId = signal<string | undefined>(undefined);

  protected readonly invitations = signal<UserInvitation[]>([]);
  protected readonly invitationsTotal = signal(0);
  protected readonly loadingInvitations = signal(false);

  protected readonly loginHistory = signal<LoginHistoryEntry[]>([]);
  protected readonly loginHistoryTotal = signal(0);
  protected readonly loadingHistory = signal(false);
  protected readonly suspiciousOnly = signal(false);

  protected readonly auditLogs = signal<AuditLog[]>([]);
  protected readonly auditTotal = signal(0);
  protected readonly loadingAudits = signal(false);

  protected readonly inviteDialogOpen = signal(false);
  protected readonly editDialogOpen = signal(false);
  protected readonly editingUserId = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly dialogError = signal<ApiError | null>(null);

  protected readonly userRows = computed(() => this.users() as unknown as Record<string, unknown>[]);
  protected readonly invitationRows = computed(() => this.invitations() as unknown as Record<string, unknown>[]);
  protected readonly loginHistoryRows = computed(() => this.loginHistory() as unknown as Record<string, unknown>[]);
  protected readonly auditRows = computed(() => this.auditLogs() as unknown as Record<string, unknown>[]);

  protected readonly canInvite = computed(() => this.auth.hasPermission('users.invite'));
  protected readonly canUpdateUsers = computed(() => this.auth.hasPermission('users.update'));
  protected readonly canManageRoles = computed(() => this.auth.hasPermission('users.manage_roles'));
  protected readonly canManageStatus = computed(() => this.auth.hasPermission('users.manage_status'));
  protected readonly canRevokeAllSessions = computed(() => this.auth.hasPermission('sessions.manage_all'));
  protected readonly canViewLoginHistory = computed(() => this.auth.hasPermission('security.login_history.read'));
  protected readonly canViewAuditLogs = computed(() => this.auth.hasPermission('security.audit.read'));

  private lastUserQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 20, searchTerm: '', sortDirection: 'asc' };
  private lastInviteQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 20, searchTerm: '', sortDirection: 'desc' };
  private lastHistoryQuery: DataTableQueryChange = { pageNumber: 1, pageSize: 20, searchTerm: '', sortDirection: 'desc' };

  protected readonly userColumns: DataTableColumn[] = [
    { field: 'firstName', header: 'User', sortable: true },
    { field: 'roles', header: 'Roles' },
    { field: 'isActive', header: 'Status' },
    { field: 'lastLoginAtUtc', header: 'Last Login' },
    { field: 'id', header: 'Actions', align: 'right' }
  ];

  protected readonly invitationColumns: DataTableColumn[] = [
    { field: 'email', header: 'Invitee' },
    { field: 'roleName', header: 'Assigned Role' },
    { field: 'status', header: 'Status' },
    { field: 'expiresAtUtc', header: 'Expires' },
    { field: 'id', header: 'Action', align: 'right' }
  ];

  protected readonly loginHistoryColumns: DataTableColumn[] = [
    { field: 'occurredAtUtc', header: 'Timestamp' },
    { field: 'email', header: 'Email' },
    { field: 'succeeded', header: 'Outcome' },
    { field: 'ipAddress', header: 'IP Address' },
    { field: 'suspiciousReason', header: 'Notes' }
  ];

  protected readonly auditColumns: DataTableColumn[] = [
    { field: 'occurredAtUtc', header: 'Timestamp' },
    { field: 'action', header: 'Action' },
    { field: 'actorId', header: 'Actor' },
    { field: 'entityName', header: 'Target' },
    { field: 'correlationId', header: 'Correlation ID' }
  ];

  protected readonly inviteForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    roleId: ['', [Validators.required]]
  });

  protected readonly editForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName: ['', [Validators.required, Validators.minLength(2)]],
    phoneNumber: [''],
    jobTitle: [''],
    isActive: [true],
    roleIds: [[] as string[], [Validators.required]]
  });

  ngOnInit(): void {
    this.iamApi.getRoles({ pageNumber: 1, pageSize: 100, sortDirection: 'asc' }).subscribe({
      next: (res) => this.roles.set(res.items)
    });
    this.loadUsers(this.lastUserQuery);
  }

  protected loadUsers(query: DataTableQueryChange): void {
    this.lastUserQuery = query;
    this.loadingUsers.set(true);
    this.usersError.set(null);

    this.iamApi.getUsers(query, { roleId: this.filterRoleId() }).subscribe({
      next: (res) => {
        this.users.set(res.items);
        this.usersTotal.set(res.totalCount);
        this.loadingUsers.set(false);
      },
      error: (err: ApiError) => {
        this.usersError.set(err);
        this.loadingUsers.set(false);
      }
    });
  }

  protected reloadUsers(): void {
    this.loadUsers(this.lastUserQuery);
  }

  protected onRoleFilterChange(roleId: string | undefined): void {
    this.filterRoleId.set(roleId || undefined);
    this.loadUsers({ ...this.lastUserQuery, pageNumber: 1 });
  }

  protected openInviteDialog(): void {
    this.dialogError.set(null);
    this.inviteForm.reset({ firstName: '', lastName: '', email: '', roleId: '' });
    this.inviteDialogOpen.set(true);
  }

  protected submitInvite(): void {
    this.inviteForm.markAllAsTouched();
    if (this.inviteForm.invalid) return;

    this.saving.set(true);
    this.dialogError.set(null);

    this.iamApi.inviteUser(this.inviteForm.getRawValue()).subscribe({
      next: (inv) => {
        this.saving.set(false);
        this.inviteDialogOpen.set(false);
        this.notifications.success('Invitation Sent', `Invited ${inv.email} as ${inv.roleName}.`);
        this.loadInvitations(this.lastInviteQuery);
      },
      error: (err: ApiError) => {
        this.dialogError.set(err);
        this.saving.set(false);
      }
    });
  }

  protected openEditUser(user: UserListItem): void {
    this.dialogError.set(null);
    this.editingUserId.set(user.id);

    this.iamApi.getUser(user.id).subscribe({
      next: (detail) => {
        this.editForm.patchValue({
          firstName: detail.firstName,
          lastName: detail.lastName,
          phoneNumber: detail.phoneNumber ?? '',
          jobTitle: detail.jobTitle ?? '',
          isActive: detail.isActive,
          roleIds: detail.roleIds
        });
        this.editDialogOpen.set(true);
      }
    });
  }

  protected submitEditUser(): void {
    this.editForm.markAllAsTouched();
    const userId = this.editingUserId();
    if (!userId || this.editForm.invalid) return;

    this.saving.set(true);
    this.dialogError.set(null);
    const val = this.editForm.getRawValue();

    this.iamApi
      .updateUser(userId, {
        firstName: val.firstName,
        lastName: val.lastName,
        phoneNumber: val.phoneNumber || null,
        jobTitle: val.jobTitle || null,
        isActive: val.isActive
      })
      .subscribe({
        next: () => {
          if (this.canManageRoles() && val.roleIds.length > 0) {
            this.iamApi.assignUserRoles(userId, val.roleIds).subscribe({
              next: () => {
                this.saving.set(false);
                this.editDialogOpen.set(false);
                this.notifications.success('User Updated', 'Profile and role assignments saved.');
                this.reloadUsers();
              },
              error: (err: ApiError) => {
                this.dialogError.set(err);
                this.saving.set(false);
              }
            });
          } else {
            this.saving.set(false);
            this.editDialogOpen.set(false);
            this.notifications.success('User Updated', 'User details saved.');
            this.reloadUsers();
          }
        },
        error: (err: ApiError) => {
          this.dialogError.set(err);
          this.saving.set(false);
        }
      });
  }

  protected async toggleLockout(user: UserListItem): Promise<void> {
    const locking = !user.isLockedOut;
    const confirmed = await this.confirmDialog.confirm({
      header: locking ? 'Lock User Account' : 'Unlock User Account',
      message: locking
        ? `Lock "${user.email}" and terminate all active sessions?`
        : `Unlock "${user.email}" so they can sign in again?`,
      severity: locking ? 'danger' : 'primary',
      acceptLabel: locking ? 'Lock Account' : 'Unlock'
    });
    if (!confirmed) return;

    this.iamApi.setUserLockout(user.id, locking, locking ? 'Locked by administrator' : undefined).subscribe({
      next: () => {
        this.notifications.success(locking ? 'Account Locked' : 'Account Unlocked', user.email);
        this.reloadUsers();
      }
    });
  }

  protected async revokeSessions(user: UserListItem): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Revoke All User Sessions',
      message: `Force sign-out across every device for "${user.email}"?`,
      severity: 'danger',
      acceptLabel: 'Revoke Sessions'
    });
    if (!confirmed) return;

    this.iamApi.revokeUserSessions(user.id).subscribe({
      next: () => this.notifications.success('Sessions Revoked', `Terminated all active sessions for ${user.email}.`)
    });
  }

  protected loadInvitations(query: DataTableQueryChange): void {
    this.lastInviteQuery = query;
    this.loadingInvitations.set(true);
    this.iamApi.getInvitations(query).subscribe({
      next: (res) => {
        this.invitations.set(res.items);
        this.invitationsTotal.set(res.totalCount);
        this.loadingInvitations.set(false);
      },
      error: () => this.loadingInvitations.set(false)
    });
  }

  protected async revokeInvitation(inv: UserInvitation): Promise<void> {
    const confirmed = await this.confirmDialog.confirm({
      header: 'Revoke Invitation',
      message: `Revoke pending invitation for ${inv.email}?`,
      severity: 'warn',
      acceptLabel: 'Revoke'
    });
    if (!confirmed) return;

    this.iamApi.revokeInvitation(inv.id).subscribe({
      next: () => {
        this.notifications.info('Invitation Revoked', inv.email);
        this.loadInvitations(this.lastInviteQuery);
      }
    });
  }

  protected loadLoginHistory(query: DataTableQueryChange): void {
    this.lastHistoryQuery = query;
    this.loadingHistory.set(true);
    this.iamApi.getLoginHistory(query, { suspiciousOnly: this.suspiciousOnly() || undefined }).subscribe({
      next: (res) => {
        this.loginHistory.set(res.items);
        this.loginHistoryTotal.set(res.totalCount);
        this.loadingHistory.set(false);
      },
      error: () => this.loadingHistory.set(false)
    });
  }

  protected toggleSuspiciousFilter(enabled: boolean): void {
    this.suspiciousOnly.set(enabled);
    this.loadLoginHistory({ ...this.lastHistoryQuery, pageNumber: 1 });
  }

  protected loadAuditLogs(query: DataTableQueryChange): void {
    this.loadingAudits.set(true);
    this.iamApi.getSecurityAuditLogs(query).subscribe({
      next: (res) => {
        this.auditLogs.set(res.items);
        this.auditTotal.set(res.totalCount);
        this.loadingAudits.set(false);
      },
      error: () => this.loadingAudits.set(false)
    });
  }
}
