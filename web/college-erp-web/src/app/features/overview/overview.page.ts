import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { AuthService } from '@core/auth/auth.service';
import { SAAS_FEATURES, SubscriptionEntitlementService } from '@core/saas/subscription-entitlement.service';
import { ApiError } from '@core/models/api-error.model';
import {
  SystemHealth,
  SystemStatus,
  ValidationProbeResponse
} from '@core/models/system-status.model';
import { NotificationService } from '@core/services/notification.service';
import { SystemApiService } from '@core/services/system-api.service';
import { TenantContextService } from '@core/services/tenant-context.service';
import { MetricAccent, MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { DataTableColumn, DataTableComponent } from '@shared/ui/data-table/data-table.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { FormFieldComponent } from '@shared/ui/form-field/form-field.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';

interface LaunchpadTile {
  title: string;
  description: string;
  route: string;
  icon: string;
  accent: MetricAccent;
  tag: string;
  requiresAuth?: boolean;
  platformAdminOnly?: boolean;
  permission?: string;
  anyPermissions?: string[];
  feature?: string;
  anyFeatures?: string[];
}

@Component({
  selector: 'app-overview-page',
  standalone: true,
  imports: [
    CommonModule,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonModule,
    InputTextModule,
    InputNumberModule,
    MetricCardComponent,
    StatusBadgeComponent,
    DataTableComponent,
    ErrorStateComponent,
    FormFieldComponent,
    SkeletonLoaderComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <!-- Crisp Enterprise ERP Operations Header -->
      <section
        class="surface-card relative overflow-hidden px-5 py-4 flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4 border-l-4 border-l-[var(--brand-primary)] animate-card-enter"
      >
        <div class="space-y-1.5 min-w-0">
          <div class="flex flex-wrap items-center gap-2">
            <span
              class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded text-[10px] font-bold uppercase tracking-wider bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border border-[var(--tint-violet-border)]"
            >
              <span class="w-1.5 h-1.5 rounded-full bg-emerald-500 animate-pulse-soft" aria-hidden="true"></span>
              Enterprise ERP Workspace
            </span>

            @if (activeScopeLabel()) {
              <span
                class="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded text-[11px] font-semibold bg-[var(--surface-subtle)] text-[var(--text-secondary)] border border-[var(--border-subtle)]"
              >
                <i class="pi pi-building text-[10px]" aria-hidden="true"></i>
                {{ activeScopeLabel() }}
              </span>
            }
          </div>

          @if (auth.user(); as currentUser) {
            <h1 class="text-xl sm:text-2xl font-bold tracking-tight m-0 text-[var(--text-primary)]">
              Welcome back, {{ currentUser.firstName }}
            </h1>
            <p class="text-xs text-[var(--text-secondary)] m-0 leading-relaxed">
              Signed in as <strong class="text-[var(--text-primary)]">{{ currentUser.displayName }}</strong> ({{ currentUser.roles.join(', ') }}). Select an ERP module below or switch institution context from the top utility bar.
            </p>
          } @else {
            <h1 class="text-xl sm:text-2xl font-bold tracking-tight m-0 text-[var(--text-primary)]">
              CollegeERP Command Center
            </h1>
            <p class="text-xs text-[var(--text-secondary)] m-0 leading-relaxed">
              Unified Multi-College Education ERP powered by .NET 10, Clean Architecture, and strict tenant isolation.
            </p>
          }
        </div>

        <div class="flex flex-wrap items-center gap-2 shrink-0">
          @if (!auth.isAuthenticated()) {
            <a routerLink="/auth/login" class="no-underline">
              <p-button label="Sign In to ERP" icon="pi pi-sign-in" size="small" />
            </a>
          }
          @if (auth.isPlatformAdmin()) {
            <p-button label="OpenAPI Docs" icon="pi pi-book" size="small" severity="secondary" [outlined]="true" (onClick)="openApiDocs()" />
          }
          <p-button
            label="Refresh Telemetry"
            icon="pi pi-refresh"
            size="small"
            severity="secondary"
            [outlined]="true"
            [loading]="loading()"
            (onClick)="loadSystemDiagnostics()"
          />
        </div>
      </section>

      @if (upgradeFeatureBanner(); as upgradeLabel) {
        <section class="surface-card p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 border-l-4 border-l-amber-500">
          <div class="space-y-0.5 text-xs">
            <div class="font-bold text-[var(--text-primary)]">
              <i class="pi pi-lock mr-1.5 text-amber-500"></i>
              Module Not Included in Current Plan: {{ upgradeLabel }}
            </div>
            <div class="text-[var(--text-secondary)]">
              Active plan: <strong>{{ entitlements.planName() || 'Starter' }}</strong>. Upgrade your subscription plan or enable a feature override to unlock this workspace.
            </div>
          </div>
          @if (auth.hasAnyPermission(['saas.billing.manage', 'subscriptions.manage'])) {
            <a routerLink="/saas/commercial" class="no-underline shrink-0">
              <p-button label="Manage Subscription Plan" icon="pi pi-arrow-up-right" size="small" />
            </a>
          }
        </section>
      }

      @if (auth.isPlatformAdmin() && tenantContext.colleges().length === 0 && !tenantContext.loading()) {
        <section class="surface-card p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-l-4 border-l-[var(--brand-primary)]">
          <div class="space-y-1">
            <h2 class="text-sm font-bold text-[var(--text-primary)] m-0">Production Platform Ready — Onboard Your First College</h2>
            <p class="text-xs text-[var(--text-secondary)] m-0">
              No institution tenants exist yet. Launch the onboarding wizard to register your first college, campuses, INR subscription, and college owner.
            </p>
          </div>
          <a routerLink="/saas/onboarding" class="no-underline shrink-0">
            <p-button label="Onboard First College" icon="pi pi-plus-circle" size="small" />
          </a>
        </section>
      }

      @if (error() && !status()) {
        <app-error-state
          [title]="error()!.title"
          [detail]="error()!.detail"
          [correlationId]="error()!.correlationId"
          (retry)="loadSystemDiagnostics()"
        />
      } @else {
        <!-- Live KPI Row (Platform Admin sees full infrastructure telemetry) -->
        @if (auth.isPlatformAdmin()) {
          <section
            class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 animate-stagger"
            aria-label="Platform metrics"
          >
            <app-metric-card
              label="Platform Status"
              accent="emerald"
              [value]="status()?.overallStatus ?? '—'"
              [badgeLabel]="status()?.environment"
              [badgeTone]="statusTone()"
              [hint]="status() ? 'API ' + status()!.apiVersion + ' • v' + status()!.version : undefined"
              icon="pi pi-shield"
              [loading]="loading()"
            />

            <app-metric-card
              label="Database Probe"
              accent="cyan"
              [value]="status()?.database?.status ?? '—'"
              [badgeLabel]="status()?.database?.isConnected ? 'SQL Ready' : 'Not Connected'"
              [badgeTone]="status()?.database?.isConnected ? 'success' : 'warning'"
              [hint]="status() ? 'Latency: ' + status()!.database.latencyMs + ' ms' : undefined"
              icon="pi pi-database"
              [loading]="loading()"
            />

            <app-metric-card
              label="Runtime & Uptime"
              accent="violet"
              [value]="formattedUptime()"
              [hint]="status()?.runtimeVersion ?? 'Checking .NET runtime...'"
              icon="pi pi-bolt"
              [loading]="loading()"
            />

            <app-metric-card
              label="Registered Modules"
              accent="indigo"
              [value]="moduleCount()"
              badgeLabel="Modular Monolith"
              badgeTone="info"
              [hint]="health() ? 'Health check in ' + health()!.totalDurationMs + ' ms' : undefined"
              icon="pi pi-th-large"
              [loading]="loading()"
            />
          </section>
        }

        <!-- Interactive Colorful Module Launchpad -->
        <section class="space-y-4">
          <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2">
            <div>
              <h2 class="text-lg font-bold tracking-tight text-[var(--text-primary)] m-0">
                ERP Workspaces &amp; Public Portals
              </h2>
              <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                Direct 1-click navigation to every module and self-service portal available to your account.
              </p>
            </div>
            @if (auth.isPlatformAdmin()) {
              <div class="flex items-center gap-2">
                <button
                  type="button"
                  (click)="openApiDocs()"
                  class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-semibold bg-[var(--surface-card)] hover:bg-[var(--surface-hover)] text-[var(--text-secondary)] border border-[var(--border-subtle)] cursor-pointer transition-colors"
                >
                  <i class="pi pi-book text-xs text-[var(--text-brand)]"></i>
                  <span>OpenAPI / Scalar Docs</span>
                </button>
              </div>
            }
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4 animate-stagger">
            @for (tile of visibleTiles(); track tile.route + tile.title) {
              <a
                [routerLink]="tile.route"
                class="surface-card surface-card-interactive group relative overflow-hidden p-4 no-underline flex flex-col justify-between gap-3"
              >
                <div
                  class="absolute inset-x-0 top-0 h-[3px] opacity-85"
                  [style.background]="tileGradient(tile.accent)"
                  aria-hidden="true"
                ></div>

                <div class="flex items-start justify-between gap-3 pt-0.5">
                  <span
                    class="w-10 h-10 rounded-xl flex items-center justify-center text-white shrink-0 shadow-sm"
                    [style.background]="tileGradient(tile.accent)"
                    aria-hidden="true"
                  >
                    <i [class]="tile.icon" class="text-sm"></i>
                  </span>
                  <span
                    class="text-[10px] font-semibold uppercase tracking-wider px-2 py-0.5 rounded-full border"
                    [class]="tileTagClasses(tile.accent)"
                  >
                    {{ tile.tag }}
                  </span>
                </div>

                <div>
                  <div class="flex items-center justify-between gap-2">
                    <h3 class="text-sm font-bold text-[var(--text-primary)] group-hover:text-[var(--text-brand)] transition-colors m-0">
                      {{ tile.title }}
                    </h3>
                    <i
                      class="pi pi-arrow-right text-xs text-[var(--text-muted)] group-hover:text-[var(--text-brand)] group-hover:translate-x-0.5 transition-all"
                      aria-hidden="true"
                    ></i>
                  </div>
                  <p class="text-xs text-[var(--text-secondary)] mt-1 mb-0 leading-relaxed">
                    {{ tile.description }}
                  </p>
                </div>
              </a>
            }
          </div>
        </section>

        <!-- Platform Diagnostics & Runtime Telemetry (Platform Super Admin Only) -->
        @if (auth.isPlatformAdmin()) {
          <section class="space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h2 class="text-lg font-bold tracking-tight text-[var(--text-primary)] m-0">
                Platform Health &amp; Diagnostics Studio
              </h2>
              <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                Live ASP.NET Core health probes, modular monolith schema registry, and FluentValidation testbed.
              </p>
            </div>

            <div
              class="inline-flex p-1 rounded-xl bg-[var(--surface-muted)] border border-[var(--border-subtle)] gap-1"
              role="tablist"
              aria-label="Diagnostics views"
            >
              <button
                type="button"
                role="tab"
                [attr.aria-selected]="diagnosticsTab() === 'telemetry'"
                (click)="diagnosticsTab.set('telemetry')"
                class="px-3 py-1.5 rounded-lg text-xs font-semibold border-0 cursor-pointer transition-all"
                [class]="
                  diagnosticsTab() === 'telemetry'
                    ? 'bg-[var(--surface-card)] text-[var(--text-brand)] shadow-xs'
                    : 'bg-transparent text-[var(--text-secondary)] hover:text-[var(--text-primary)]'
                "
              >
                Health &amp; Modules
              </button>
              <button
                type="button"
                role="tab"
                [attr.aria-selected]="diagnosticsTab() === 'probe'"
                (click)="diagnosticsTab.set('probe')"
                class="px-3 py-1.5 rounded-lg text-xs font-semibold border-0 cursor-pointer transition-all"
                [class]="
                  diagnosticsTab() === 'probe'
                    ? 'bg-[var(--surface-card)] text-[var(--text-brand)] shadow-xs'
                    : 'bg-transparent text-[var(--text-secondary)] hover:text-[var(--text-primary)]'
                "
              >
                API Validation Probe
              </button>
            </div>
          </div>

          @if (diagnosticsTab() === 'telemetry') {
            <div class="grid grid-cols-1 xl:grid-cols-2 gap-6">
              <app-data-table
                title="Dependency Health Checks"
                subtitle="Live execution of ASP.NET Core /api/v1/system/health probes"
                [columns]="healthColumns"
                [rows]="healthRows()"
                [loading]="loading()"
                [paginator]="false"
                [searchable]="false"
                emptyTitle="No health checks reported"
                emptyDescription="Health checks will appear here once the API responds."
              >
                <ng-template #rowTemplate let-check>
                  <td class="text-sm font-medium text-[var(--text-primary)] py-3">{{ check.name }}</td>
                  <td class="py-3">
                    <app-status-badge
                      [label]="check.status"
                      [tone]="mapHealthTone(check.status)"
                    />
                  </td>
                  <td class="text-sm font-mono-code text-[var(--text-secondary)] py-3">
                    {{ check.durationMs }} ms
                  </td>
                  <td class="text-xs text-[var(--text-secondary)] py-3">
                    {{ check.description || 'Operational' }}
                  </td>
                </ng-template>
              </app-data-table>

              <app-data-table
                title="Modular Monolith Registry"
                subtitle="Bounded contexts prepared for independent microservice extraction"
                [columns]="moduleColumns"
                [rows]="moduleRows()"
                [loading]="loading()"
                [paginator]="false"
                searchPlaceholder="Search modules..."
              >
                <ng-template #rowTemplate let-mod>
                  <td class="text-sm font-medium text-[var(--text-primary)] py-3">
                    <div>{{ mod.name }}</div>
                    <div class="text-xs text-[var(--text-muted)]">{{ mod.description }}</div>
                  </td>
                  <td class="text-xs font-mono-code text-[var(--text-secondary)] py-3">
                    {{ mod.schemaName }}
                  </td>
                  <td class="text-xs font-mono-code text-[var(--text-secondary)] py-3">
                    v{{ mod.version }}
                  </td>
                  <td class="py-3">
                    <app-status-badge
                      [label]="mod.isEnabled ? 'Enabled' : 'Disabled'"
                      [tone]="mod.isEnabled ? 'success' : 'neutral'"
                    />
                  </td>
                </ng-template>
              </app-data-table>
            </div>
          } @else {
            <section class="surface-card p-6 animate-card-enter">
              <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 pb-4 border-b border-[var(--border-subtle)]">
                <div>
                  <h3 class="text-base font-semibold text-[var(--text-primary)] m-0">
                    API Validation &amp; ProblemDetails Probe
                  </h3>
                  <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                    Submit directly to <code class="font-mono-code">POST /api/v1/system/validate-probe</code> to verify FluentValidation and RFC 7807 error mapping.
                  </p>
                </div>
                @if (status()) {
                  <span class="text-xs font-mono-code text-[var(--text-muted)]">
                    Server UTC: {{ status()!.serverTimeUtc | date: 'medium' }}
                  </span>
                }
              </div>

              @if (loading() && !status()) {
                <div class="pt-4">
                  <app-skeleton-loader preset="form" />
                </div>
              } @else {
                <form [formGroup]="probeForm" (ngSubmit)="submitProbe()" class="pt-5 space-y-5">
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    <app-form-field
                      label="Correlation Tag"
                      fieldId="correlationTag"
                      [required]="true"
                      hint="3-50 chars (a-z, 0-9, -, _)"
                      [control]="probeForm.controls.correlationTag"
                      [serverError]="fieldError('correlationTag')"
                    >
                      <input
                        id="correlationTag"
                        type="text"
                        pInputText
                        formControlName="correlationTag"
                        class="w-full"
                        placeholder="phase1-smoke-check"
                      />
                    </app-form-field>

                    <app-form-field
                      label="Operator Email"
                      fieldId="sampleEmail"
                      [required]="true"
                      [control]="probeForm.controls.sampleEmail"
                      [serverError]="fieldError('sampleEmail')"
                    >
                      <input
                        id="sampleEmail"
                        type="email"
                        pInputText
                        formControlName="sampleEmail"
                        class="w-full"
                        placeholder="architect@collegeerp.edu"
                      />
                    </app-form-field>

                    <app-form-field
                      label="Priority Level"
                      fieldId="priority"
                      [required]="true"
                      hint="Range: 1 to 5"
                      [control]="probeForm.controls.priority"
                      [serverError]="fieldError('priority')"
                    >
                      <p-inputnumber
                        inputId="priority"
                        formControlName="priority"
                        [showButtons]="true"
                        styleClass="w-full"
                        inputStyleClass="w-full"
                      />
                    </app-form-field>
                  </div>

                  <div class="flex flex-wrap items-center gap-3">
                    <p-button
                      type="submit"
                      label="Run Validation Probe"
                      icon="pi pi-send"
                      size="small"
                      [loading]="submittingProbe()"
                    />
                    <p-button
                      type="button"
                      label="Test Server 400 ProblemDetails"
                      icon="pi pi-exclamation-circle"
                      severity="secondary"
                      [outlined]="true"
                      size="small"
                      [loading]="submittingProbe()"
                      (onClick)="triggerInvalidServerProbe()"
                    />
                  </div>

                  @if (probeError()) {
                    <div
                      class="p-4 rounded-xl border border-[var(--status-danger-border)] bg-[var(--status-danger-bg)] text-xs space-y-1"
                      role="alert"
                    >
                      <div class="font-semibold text-[var(--status-danger-text)]">
                        {{ probeError()!.title }} (HTTP {{ probeError()!.status }})
                      </div>
                      <div class="text-[var(--text-secondary)]">{{ probeError()!.detail }}</div>
                      @if (probeError()!.correlationId) {
                        <div class="font-mono-code text-[var(--text-muted)]">
                          correlationId: {{ probeError()!.correlationId }}
                        </div>
                      }
                    </div>
                  }

                  @if (probeResult()) {
                    <div
                      class="p-4 rounded-xl border border-[var(--status-success-border)] bg-[var(--status-success-bg)] text-xs flex flex-wrap items-center justify-between gap-2"
                    >
                      <div class="font-medium text-[var(--status-success-text)]">
                        Backend validated tag "{{ probeResult()!.correlationTag }}" via {{ probeResult()!.apiVersion }}.
                      </div>
                      <div class="font-mono-code text-[var(--text-secondary)]">
                        {{ probeResult()!.processedAtUtc | date: 'medium' }}
                      </div>
                    </div>
                  }
                </form>
              }
            </section>
          }
        </section>
        }
      }
    </div>
  `
})
export class OverviewPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly systemApi = inject(SystemApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);
  protected readonly tenantContext = inject(TenantContextService);
  protected readonly entitlements = inject(SubscriptionEntitlementService);

  protected readonly upgradeFeatureBanner = signal<string | null>(null);

  protected readonly loading = signal(true);
  protected readonly submittingProbe = signal(false);
  protected readonly diagnosticsTab = signal<'telemetry' | 'probe'>('telemetry');
  protected readonly status = signal<SystemStatus | null>(null);
  protected readonly health = signal<SystemHealth | null>(null);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly probeResult = signal<ValidationProbeResponse | null>(null);
  protected readonly probeError = signal<ApiError | null>(null);

  protected readonly activeScopeLabel = computed(() => {
    const user = this.auth.user();
    if (!user) return null;
    if (this.auth.isPlatformAdmin()) {
      const college = this.tenantContext.activeCollege();
      return college ? `Active College: ${college.shortName || college.name}` : 'Platform Scope';
    }
    return user.tenantId ? (user.jobTitle || user.roles[0] || 'Institution Scope') : 'Platform Scope';
  });

  private readonly launchpadTiles: LaunchpadTile[] = [
    {
      title: 'SaaS Platform & Tenants',
      description: 'Multi-college directory, subscriptions, feature gates, and onboarding.',
      route: '/saas/dashboard',
      icon: 'pi pi-chart-bar',
      accent: 'violet',
      tag: 'SaaS',
      requiresAuth: true,
      permission: 'colleges.read'
    },
    {
      title: 'SaaS Operations & API',
      description: 'Maintenance windows, feature flags, custom domains, and webhook keys.',
      route: '/saas/operations',
      icon: 'pi pi-shield',
      accent: 'indigo',
      tag: 'Platform',
      requiresAuth: true,
      anyPermissions: ['saas.platform.manage', 'saas.support.manage']
    },
    {
      title: 'College Administration',
      description: 'Departments, courses, classrooms, calendars, notices, and workflows.',
      route: '/admin/overview',
      icon: 'pi pi-building',
      accent: 'indigo',
      tag: 'Admin',
      requiresAuth: true,
      permission: 'admin.structure.read'
    },
    {
      title: 'Admissions & Merit',
      description: 'Cycles, configurable forms, entrance exams, seat allocation, and enrollment.',
      route: '/admissions/dashboard',
      icon: 'pi pi-id-card',
      accent: 'emerald',
      tag: 'Admissions',
      requiresAuth: true,
      permission: 'admissions.read'
    },
    {
      title: 'Student SIS & Directory',
      description: 'Full lifecycle, ID cards, registrations, promotions, and certificates.',
      route: '/students/directory',
      icon: 'pi pi-users',
      accent: 'cyan',
      tag: 'Students',
      requiresAuth: true,
      permission: 'students.read'
    },
    {
      title: 'Student Portal',
      description: 'Personal overview, attendance, timetable, results, fees, and services.',
      route: '/students/portal',
      icon: 'pi pi-home',
      accent: 'cyan',
      tag: 'Portal',
      requiresAuth: true,
      permission: 'students.portal'
    },
    {
      title: 'Faculty & Workload',
      description: 'Faculty directory, subject allocation, workload balance, and leave approvals.',
      route: '/faculty/directory',
      icon: 'pi pi-briefcase',
      accent: 'violet',
      tag: 'Faculty',
      requiresAuth: true,
      permission: 'faculty.read'
    },
    {
      title: 'Faculty Portal',
      description: 'Today’s classes, class attendance, assignments, and marks entry.',
      route: '/faculty/portal',
      icon: 'pi pi-desktop',
      accent: 'violet',
      tag: 'Portal',
      requiresAuth: true,
      permission: 'faculty.portal'
    },
    {
      title: 'Timetable & Attendance',
      description: 'Conflict-free scheduling, QR attendance, biometric sync, and analytics.',
      route: '/timetable-attendance/timetables',
      icon: 'pi pi-calendar',
      accent: 'amber',
      tag: 'Schedule',
      requiresAuth: true,
      permission: 'timetable.read'
    },
    {
      title: 'Examinations & Results',
      description: 'Exam halls, question banks, marks verification, GPA, and grade cards.',
      route: '/exams/dashboard',
      icon: 'pi pi-verified',
      accent: 'rose',
      tag: 'Exams',
      requiresAuth: true,
      permission: 'exams.read'
    },
    {
      title: 'Finance & Fee Collection',
      description: 'Fee structures, concessions, online/offline receipts, and ledger exports.',
      route: '/finance/dashboard',
      icon: 'pi pi-wallet',
      accent: 'emerald',
      tag: 'Finance',
      requiresAuth: true,
      permission: 'finance.read'
    },
    {
      title: 'Learning (LMS)',
      description: 'Modules, video lessons, quizzes, assignments, forums, and certificates.',
      route: '/lms/catalog',
      icon: 'pi pi-graduation-cap',
      accent: 'violet',
      tag: 'LMS',
      requiresAuth: true,
      anyPermissions: ['lms.read', 'lms.learn']
    },
    {
      title: 'Library, Hostel & Transport',
      description: 'Books & barcodes, room/bed allocation, and fleet routes & GPS.',
      route: '/campus/library',
      icon: 'pi pi-book',
      accent: 'amber',
      tag: 'Campus',
      requiresAuth: true,
      anyPermissions: ['campus.library.read', 'campus.self'],
      anyFeatures: [SAAS_FEATURES.LIBRARY_MANAGEMENT, SAAS_FEATURES.HOSTEL_MANAGEMENT, SAAS_FEATURES.TRANSPORT_MANAGEMENT]
    },
    {
      title: 'HR, Payroll & Placement',
      description: 'Employees, statutory payroll, drives, interviews, and recruiter offers.',
      route: '/hr/employees',
      icon: 'pi pi-chart-line',
      accent: 'indigo',
      tag: 'HR & Jobs',
      requiresAuth: true,
      anyPermissions: ['hr.read', 'hr.self']
    },
    {
      title: 'Parent & Student Services',
      description: 'Parent portal dashboard, bonafide/TC certificates, grievances, and helpdesk.',
      route: '/services/parent-portal',
      icon: 'pi pi-heart',
      accent: 'emerald',
      tag: 'Services',
      requiresAuth: true,
      anyPermissions: ['parent.portal', 'parent.manage'],
      feature: SAAS_FEATURES.PARENT_PORTAL
    },
    {
      title: 'Reporting & Analytics',
      description: 'Role dashboards, drill-downs, QuestPDF & ClosedXML Excel exports.',
      route: '/reporting/analytics',
      icon: 'pi pi-chart-pie',
      accent: 'cyan',
      tag: 'Analytics',
      requiresAuth: true,
      permission: 'reporting.read',
      feature: SAAS_FEATURES.ADVANCED_ANALYTICS
    },
    {
      title: 'Website CMS Studio',
      description: 'Manage pages, news, photo/video galleries, downloads, and SEO sitemap.',
      route: '/website/cms',
      icon: 'pi pi-sliders-h',
      accent: 'cyan',
      tag: 'CMS',
      requiresAuth: true,
      permission: 'website.read'
    },
    {
      title: 'Identity & Access (IAM)',
      description: 'Users, custom roles, permission matrix, security audit, and login history.',
      route: '/iam/users',
      icon: 'pi pi-lock',
      accent: 'rose',
      tag: 'Security',
      requiresAuth: true,
      permission: 'users.read'
    },
    {
      title: 'Public College Websites',
      description: 'Explore live Northstar Institute & Crestview College public websites.',
      route: '/site',
      icon: 'pi pi-globe',
      accent: 'cyan',
      tag: 'Public'
    },
    {
      title: 'Online Admission Portal',
      description: 'Browse open admission cycles and submit online applications.',
      route: '/admissions/portal',
      icon: 'pi pi-sparkles',
      accent: 'emerald',
      tag: 'Public'
    },
    {
      title: 'QR Certificate Verification',
      description: 'Verify authentic Bonafide, Transfer, Migration, and No-Dues certificates via QR.',
      route: '/verify-certificate',
      icon: 'pi pi-qrcode',
      accent: 'amber',
      tag: 'Public'
    },
    {
      title: 'Design System Showcase',
      description: 'Inspect theme tokens, animated surfaces, tables, badges, and controls.',
      route: '/design-system',
      icon: 'pi pi-palette',
      accent: 'violet',
      tag: 'UI Kit',
      requiresAuth: true,
      platformAdminOnly: true
    }
  ];

  protected readonly visibleTiles = computed(() =>
    this.launchpadTiles.filter((tile) => {
      if (tile.requiresAuth && !this.auth.isAuthenticated()) {
        return false;
      }
      if (tile.platformAdminOnly && !this.auth.isPlatformAdmin()) {
        return false;
      }
      if (tile.permission && !this.auth.hasPermission(tile.permission)) {
        return false;
      }
      if (tile.anyPermissions && !tile.anyPermissions.some((p) => this.auth.hasPermission(p))) {
        return false;
      }
      if (tile.feature && !this.entitlements.hasFeature(tile.feature)) {
        return false;
      }
      if (tile.anyFeatures && !this.entitlements.hasAnyFeature(tile.anyFeatures)) {
        return false;
      }
      return true;
    })
  );

  protected readonly healthColumns: DataTableColumn[] = [
    { field: 'name', header: 'Check' },
    { field: 'status', header: 'Status' },
    { field: 'durationMs', header: 'Duration' },
    { field: 'description', header: 'Details' }
  ];

  protected readonly moduleColumns: DataTableColumn[] = [
    { field: 'name', header: 'Module' },
    { field: 'schemaName', header: 'DB Schema' },
    { field: 'version', header: 'Version' },
    { field: 'isEnabled', header: 'State' }
  ];

  protected readonly probeForm = this.fb.nonNullable.group({
    correlationTag: ['phase1-foundation', [Validators.required, Validators.minLength(3)]],
    sampleEmail: ['architect@collegeerp.edu', [Validators.required, Validators.email]],
    priority: [2, [Validators.required]]
  });

  protected readonly healthRows = computed(
    () => (this.health()?.checks ?? []) as unknown as Record<string, unknown>[]
  );

  protected readonly moduleRows = computed(
    () => (this.status()?.modules ?? []) as unknown as Record<string, unknown>[]
  );

  protected readonly statusTone = computed<BadgeTone>(() => {
    const s = this.status()?.overallStatus;
    if (s === 'Healthy') return 'success';
    if (s === 'Degraded') return 'warning';
    return 'danger';
  });

  protected readonly formattedUptime = computed(() => {
    const seconds = this.status()?.uptimeSeconds;
    if (seconds === undefined) return '—';
    if (seconds < 60) return `${seconds}s`;
    const mins = Math.floor(seconds / 60);
    const rem = seconds % 60;
    return `${mins}m ${rem}s`;
  });

  protected readonly moduleCount = computed(() => {
    const modules = this.status()?.modules;
    return modules ? `${modules.length} Active` : '—';
  });

  ngOnInit(): void {
    const blockedFeature = this.route.snapshot.queryParamMap.get('upgradeFeature');
    if (blockedFeature) {
      this.upgradeFeatureBanner.set(this.entitlements.getFeatureDisplayName(blockedFeature));
    }
    this.loadSystemDiagnostics();
  }

  protected loadSystemDiagnostics(): void {
    this.loading.set(true);
    this.error.set(null);

    forkJoin({
      status: this.systemApi.getStatus(false),
      health: this.systemApi.getHealth()
    }).subscribe({
      next: ({ status, health }) => {
        this.status.set(status);
        this.health.set(health);
        this.loading.set(false);
      },
      error: (err: ApiError) => {
        this.error.set(err);
        this.loading.set(false);
      }
    });
  }

  protected submitProbe(): void {
    this.probeForm.markAllAsTouched();
    if (this.probeForm.invalid) {
      return;
    }

    this.sendProbe(this.probeForm.getRawValue());
  }

  protected triggerInvalidServerProbe(): void {
    this.sendProbe({
      correlationTag: '!',
      sampleEmail: 'invalid-email',
      priority: 99
    });
  }

  protected fieldError(field: string): string | null {
    const messages = this.probeError()?.validationErrors?.[field];
    return messages?.length ? messages[0] : null;
  }

  protected mapHealthTone(status: string): BadgeTone {
    switch (status.toLowerCase()) {
      case 'healthy':
        return 'success';
      case 'degraded':
        return 'warning';
      default:
        return 'danger';
    }
  }

  protected tileGradient(accent: MetricAccent): string {
    switch (accent) {
      case 'emerald':
        return 'var(--gradient-emerald)';
      case 'amber':
        return 'var(--gradient-amber)';
      case 'rose':
        return 'var(--gradient-rose)';
      case 'cyan':
        return 'var(--gradient-cyan)';
      case 'violet':
        return 'var(--gradient-violet)';
      default:
        return 'var(--gradient-indigo)';
    }
  }

  protected tileTagClasses(accent: MetricAccent): string {
    switch (accent) {
      case 'emerald':
        return 'bg-[var(--tint-emerald-bg)] text-[var(--tint-emerald-text)] border-[var(--tint-emerald-border)]';
      case 'amber':
        return 'bg-[var(--tint-amber-bg)] text-[var(--tint-amber-text)] border-[var(--tint-amber-border)]';
      case 'rose':
        return 'bg-[var(--tint-rose-bg)] text-[var(--tint-rose-text)] border-[var(--tint-rose-border)]';
      case 'cyan':
        return 'bg-[var(--tint-cyan-bg)] text-[var(--tint-cyan-text)] border-[var(--tint-cyan-border)]';
      case 'violet':
        return 'bg-[var(--tint-violet-bg)] text-[var(--tint-violet-text)] border-[var(--tint-violet-border)]';
      default:
        return 'bg-[var(--tint-indigo-bg)] text-[var(--tint-indigo-text)] border-[var(--tint-indigo-border)]';
    }
  }

  protected openApiDocs(): void {
    if (typeof window !== 'undefined') {
      window.open('/scalar/v1', '_blank', 'noopener,noreferrer');
    }
  }

  private sendProbe(payload: { correlationTag: string; sampleEmail: string; priority: number }): void {
    this.submittingProbe.set(true);
    this.probeError.set(null);
    this.probeResult.set(null);

    this.systemApi.validateProbe(payload).subscribe({
      next: (res) => {
        this.probeResult.set(res);
        this.submittingProbe.set(false);
        this.notifications.success('Probe Validated', 'Backend accepted and processed the payload.');
      },
      error: (err: ApiError) => {
        this.probeError.set(err);
        this.submittingProbe.set(false);
        this.notifications.warn(err.title, err.detail);
      }
    });
  }
}
