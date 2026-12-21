import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { PermissionGroup, RoleDetail, RoleSummary } from '@core/auth/auth.models';
import { AuthService } from '@core/auth/auth.service';
import { IamApiService } from '@core/auth/iam-api.service';
import { ApiError } from '@core/models/api-error.model';
import { NotificationService } from '@core/services/notification.service';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-permission-matrix-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    InputTextModule,
    SelectModule,
    PageHeaderComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-page-header
        eyebrow="Identity & Access"
        title="Permission Matrix"
        subtitle="Inspect and assign granular module permissions per role with tenant-scope enforcement."
      >
        @if (canAssign() && selectedRole() && !isLockedSuperAdmin()) {
          <p-button
            label="Save Permission Grants"
            icon="pi pi-check"
            size="small"
            [disabled]="!isDirty()"
            [loading]="saving()"
            (onClick)="savePermissions()"
          />
        }
      </app-page-header>

      @if (loading()) {
        <app-skeleton-loader preset="table" [rows]="6" />
      } @else if (error() && roles().length === 0) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" (retry)="loadInitial()" />
      } @else {
        <section class="surface-card p-5 flex flex-col md:flex-row md:items-center justify-between gap-4">
          <div class="flex flex-col sm:flex-row sm:items-center gap-3 flex-1">
            <label for="matrixRole" class="text-xs font-semibold uppercase tracking-wider text-[var(--text-muted)] shrink-0">
              Target Role
            </label>
            <p-select
              inputId="matrixRole"
              [options]="roles()"
              optionLabel="name"
              optionValue="id"
              [ngModel]="selectedRoleId()"
              (ngModelChange)="selectRole($event)"
              styleClass="w-full sm:w-72"
            />
            @if (selectedRole()) {
              <app-status-badge [label]="selectedRole()!.scope" [tone]="selectedRole()!.scope === 'Platform' ? 'info' : 'neutral'" />
              @if (isLockedSuperAdmin()) {
                <app-status-badge label="Protected Role" tone="warning" [dot]="false" />
              }
            }
          </div>

          <div class="flex items-center gap-2">
            <span class="relative inline-flex items-center">
              <i class="pi pi-search text-xs text-[var(--text-muted)] absolute left-3 pointer-events-none"></i>
              <input
                type="search"
                pInputText
                [ngModel]="searchTerm()"
                (ngModelChange)="searchTerm.set($event)"
                placeholder="Filter permissions..."
                class="pl-8 pr-3 py-1.5 text-sm w-56"
                aria-label="Filter permissions"
              />
            </span>
          </div>
        </section>

        @if (error()) {
          <div class="p-3 rounded-lg border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs text-[var(--status-danger-text)]" role="alert">
            {{ error()!.detail }}
          </div>
        }

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-5">
          @for (group of filteredGroups(); track group.module) {
            <section class="surface-card overflow-hidden flex flex-col">
              <div class="px-5 py-3.5 border-b border-[var(--border-subtle)] bg-[var(--surface-muted)] flex items-center justify-between gap-2">
                <div>
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">{{ group.module }} Module</h2>
                  <div class="text-[11px] text-[var(--text-muted)]">
                    {{ countSelectedInGroup(group) }} / {{ group.permissions.length }} enabled
                  </div>
                </div>
                @if (canEditSelectedRole()) {
                  <p-button
                    [label]="isGroupAllSelected(group) ? 'Clear Module' : 'Select All'"
                    size="small"
                    severity="secondary"
                    [text]="true"
                    (onClick)="toggleModule(group)"
                  />
                }
              </div>

              <div class="divide-y divide-[var(--border-subtle)]">
                @for (perm of group.permissions; track perm.code) {
                  <div
                    class="flex items-start gap-3 px-5 py-3 hover:bg-[var(--surface-hover)] transition-colors"
                  >
                    <p-checkbox
                      [binary]="true"
                      [ngModel]="isSelected(perm.code)"
                      [disabled]="!canEditSelectedRole() || (selectedRole()?.scope === 'Tenant' && perm.scope === 'Platform')"
                      (ngModelChange)="togglePermission(perm.code, $event)"
                      [inputId]="'perm-' + perm.code"
                    />
                    <label [for]="'perm-' + perm.code" class="min-w-0 flex-1 cursor-pointer">
                      <div class="flex items-center justify-between gap-2">
                        <span class="text-sm font-medium text-[var(--text-primary)]">{{ perm.name }}</span>
                        <span class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ perm.code }}</span>
                      </div>
                      <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">{{ perm.description }}</p>
                    </label>
                  </div>
                }
              </div>
            </section>
          }
        </div>
      }
    </div>
  `
})
export class PermissionMatrixPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly iamApi = inject(IamApiService);
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly roles = signal<RoleSummary[]>([]);
  protected readonly groups = signal<PermissionGroup[]>([]);
  protected readonly selectedRoleId = signal<string>('');
  protected readonly selectedRole = signal<RoleDetail | null>(null);
  protected readonly assignedCodes = signal<Set<string>>(new Set());
  protected readonly initialCodes = signal<Set<string>>(new Set());
  protected readonly searchTerm = signal('');
  protected readonly error = signal<ApiError | null>(null);

  protected readonly canAssign = computed(() => this.auth.hasPermission('roles.assign_permissions'));
  protected readonly isLockedSuperAdmin = computed(
    () => this.selectedRole()?.name === 'Platform Super Admin'
  );
  protected readonly canEditSelectedRole = computed(
    () => this.canAssign() && !!this.selectedRole() && !this.isLockedSuperAdmin()
  );

  protected readonly isDirty = computed(() => {
    const a = this.assignedCodes();
    const b = this.initialCodes();
    if (a.size !== b.size) return true;
    for (const item of a) {
      if (!b.has(item)) return true;
    }
    return false;
  });

  protected readonly filteredGroups = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    if (!q) return this.groups();

    return this.groups()
      .map((g) => ({
        module: g.module,
        permissions: g.permissions.filter(
          (p) =>
            p.name.toLowerCase().includes(q) ||
            p.code.toLowerCase().includes(q) ||
            p.description.toLowerCase().includes(q)
        )
      }))
      .filter((g) => g.permissions.length > 0);
  });

  ngOnInit(): void {
    this.loadInitial();
  }

  protected loadInitial(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      roles: this.iamApi.getRoles({ pageNumber: 1, pageSize: 100, sortDirection: 'asc' }),
      catalog: this.iamApi.getPermissionCatalog()
    }).subscribe({
      next: ({ roles, catalog }) => {
        this.roles.set(roles.items);
        this.groups.set(catalog);

        const queryRoleId = this.route.snapshot.queryParamMap.get('roleId');
        const initialRole =
          roles.items.find((r) => r.id === queryRoleId) ?? roles.items[0] ?? null;

        if (initialRole) {
          this.selectRole(initialRole.id);
        } else {
          this.loading.set(false);
        }
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      }
    });
  }

  protected selectRole(roleId: string): void {
    this.selectedRoleId.set(roleId);
    this.error.set(null);

    this.iamApi.getRole(roleId).subscribe({
      next: (detail) => {
        this.selectedRole.set(detail);
        this.assignedCodes.set(new Set(detail.permissions));
        this.initialCodes.set(new Set(detail.permissions));
        this.loading.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      }
    });
  }

  protected isSelected(code: string): boolean {
    return this.assignedCodes().has(code);
  }

  protected togglePermission(code: string, checked: boolean): void {
    this.assignedCodes.update((prev) => {
      const next = new Set(prev);
      if (checked) {
        next.add(code);
      } else {
        next.delete(code);
      }
      return next;
    });
  }

  protected countSelectedInGroup(group: PermissionGroup): number {
    const selected = this.assignedCodes();
    return group.permissions.filter((p) => selected.has(p.code)).length;
  }

  protected isGroupAllSelected(group: PermissionGroup): boolean {
    const roleScope = this.selectedRole()?.scope;
    const eligible = group.permissions.filter(
      (p) => !(roleScope === 'Tenant' && p.scope === 'Platform')
    );
    return eligible.length > 0 && eligible.every((p) => this.assignedCodes().has(p.code));
  }

  protected toggleModule(group: PermissionGroup): void {
    const roleScope = this.selectedRole()?.scope;
    const eligible = group.permissions.filter(
      (p) => !(roleScope === 'Tenant' && p.scope === 'Platform')
    );
    const allSelected = this.isGroupAllSelected(group);

    this.assignedCodes.update((prev) => {
      const next = new Set(prev);
      for (const perm of eligible) {
        if (allSelected) {
          next.delete(perm.code);
        } else {
          next.add(perm.code);
        }
      }
      return next;
    });
  }

  protected savePermissions(): void {
    const role = this.selectedRole();
    if (!role) return;

    this.saving.set(true);
    this.error.set(null);

    this.iamApi.assignRolePermissions(role.id, Array.from(this.assignedCodes())).subscribe({
      next: async (updated) => {
        this.selectedRole.set(updated);
        this.assignedCodes.set(new Set(updated.permissions));
        this.initialCodes.set(new Set(updated.permissions));
        this.saving.set(false);
        this.notifications.success('Permissions Saved', `Updated grants for "${updated.name}".`);
        await this.auth.refreshCurrentUser();
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.saving.set(false);
      }
    });
  }
}
