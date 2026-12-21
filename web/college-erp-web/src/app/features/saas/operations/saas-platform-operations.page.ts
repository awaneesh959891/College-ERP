import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeListItem } from '@core/saas/saas.models';
import { SaasPlatformApiService } from '@core/saas-platform/saas-platform-api.service';
import {
  AnnouncementSeverity,
  MaintenanceStatusDto,
  PlatformAnnouncementDto,
  PlatformAuditDashboardDto,
  PlatformFeatureFlagDto,
  SaasSupportTicketDetailDto,
  SaasSupportTicketDto,
  SaasTicketStatus,
  TenantOffboardingRequestDto
} from '@core/saas-platform/saas-platform.models';
import { NotificationService } from '@core/services/notification.service';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-saas-platform-operations-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    TabsModule,
    TextareaModule,
    ToggleSwitchModule,
    BarChartComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MetricCardComponent,
    PageHeaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 page-enter">
      <app-page-header
        eyebrow="Platform Governance"
        title="SaaS Platform Operations & Control Center"
        description="Platform-wide audit dashboard, feature flag rollouts, maintenance mode, announcements, cross-tenant support desk, and tenant offboarding."
      >
        <div actions class="flex items-center gap-2">
          @if (maintenance()?.isCurrentlyInMaintenance) {
            <app-status-badge label="MAINTENANCE ACTIVE" tone="danger" />
          } @else {
            <app-status-badge label="PLATFORM HEALTHY" tone="success" />
          }
          <p-button label="Refresh" icon="pi pi-refresh" size="small" severity="secondary" [outlined]="true" (onClick)="loadAll()" />
        </div>
      </app-page-header>

      @if (loading()) {
        <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
          @for (i of [1, 2, 3, 4]; track i) {
            <div class="h-28 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] animate-pulse"></div>
          }
        </div>
      } @else if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadAll()" />
      } @else {
        @if (auditDashboard(); as audit) {
          <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
            <app-metric-card
              label="Audit Events (30d)"
              [value]="audit.totalEventsLast30Days.toString()"
              hint="Platform & tenant activity"
              icon="pi pi-history"
              badgeTone="info"
            />
            <app-metric-card
              label="Security Alerts"
              [value]="audit.securityAlertsCount.toString()"
              hint="Failed logins & denials"
              icon="pi pi-shield"
              [badgeTone]="audit.securityAlertsCount > 0 ? 'warning' : 'success'"
            />
            <app-metric-card
              label="Active Colleges"
              [value]="audit.activeCollegesCount.toString()"
              hint="Live tenant campuses"
              icon="pi pi-building"
              badgeTone="success"
            />
            <app-metric-card
              label="Open Support Tickets"
              [value]="audit.openSupportTicketsCount.toString()"
              hint="Cross-tenant SLA queue"
              icon="pi pi-life-ring"
              [badgeTone]="audit.openSupportTicketsCount > 0 ? 'warning' : 'neutral'"
            />
          </div>
        }

        <p-tabs value="audit">
          <p-tablist>
            <p-tab value="audit">Platform Audit Dashboard</p-tab>
            <p-tab value="flags">Feature Flags ({{ featureFlags().length }})</p-tab>
            <p-tab value="maintenance">Maintenance Mode</p-tab>
            <p-tab value="announcements">Announcements ({{ announcements().length }})</p-tab>
            <p-tab value="tickets">Support Desk ({{ tickets().length }})</p-tab>
            <p-tab value="offboarding">Tenant Offboarding ({{ offboarding().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- PLATFORM-WIDE AUDIT DASHBOARD -->
            <p-tabpanel value="audit">
              @if (auditDashboard(); as audit) {
                <div class="pt-4 space-y-6">
                  <div class="flex flex-wrap items-center gap-3">
                    <select
                      aria-label="Filter audit logs by tenant"
                      class="px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-card)] text-xs"
                      [(ngModel)]="auditFilterCollegeId"
                    >
                      <option value="">All Colleges</option>
                      @for (col of colleges(); track col.id) {
                        <option [value]="col.id">{{ col.name }}</option>
                      }
                    </select>
                    <input pInputText [(ngModel)]="auditSearch" placeholder="Search action, actor, or resource..." class="w-64" />
                    <p-button label="Filter Audit Stream" icon="pi pi-filter" size="small" (onClick)="refreshAudit()" />
                  </div>

                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold m-0">Top Audited Actions</h3>
                      @if (actionBars().length === 0) {
                        <app-empty-state title="No audit events" description="Recorded actions will chart here." />
                      } @else {
                        <app-bar-chart [data]="actionBars()" ariaLabel="Top audited actions" />
                      }
                    </div>
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                      <h3 class="text-sm font-semibold m-0">Events by Tenant</h3>
                      @if (tenantBars().length === 0) {
                        <app-empty-state title="No tenant activity" description="Tenant event breakdown appears here." />
                      } @else {
                        <app-bar-chart [data]="tenantBars()" ariaLabel="Audit events by tenant" />
                      }
                    </div>
                  </div>

                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 overflow-x-auto">
                    <table class="w-full text-left border-collapse text-xs">
                      <thead>
                        <tr class="border-b border-[var(--border-subtle)] text-[var(--text-muted)]">
                          <th class="py-2 pr-3">Time (UTC)</th>
                          <th class="py-2 pr-3">Tenant</th>
                          <th class="py-2 pr-3">Action</th>
                          <th class="py-2 pr-3">Actor</th>
                          <th class="py-2 pr-3">Resource</th>
                          <th class="py-2 pr-3">Status</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (ev of audit.recentEvents; track ev.id) {
                          <tr class="border-b border-[var(--border-subtle)]/60">
                            <td class="py-2 pr-3 font-mono-code whitespace-nowrap">{{ ev.occurredAtUtc | date: 'short' }}</td>
                            <td class="py-2 pr-3 whitespace-nowrap">{{ ev.tenantName }}</td>
                            <td class="py-2 pr-3 font-mono-code">{{ ev.action }}</td>
                            <td class="py-2 pr-3">{{ ev.actorEmail }}</td>
                            <td class="py-2 pr-3">{{ ev.resourceType || '-' }}</td>
                            <td class="py-2 pr-3">
                              <app-status-badge [label]="ev.succeeded ? 'OK' : 'Alert'" [tone]="ev.succeeded ? 'success' : 'danger'" />
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </div>
                </div>
              }
            </p-tabpanel>

            <!-- FEATURE FLAGS -->
            <p-tabpanel value="flags">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="saveFeatureFlag()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-semibold m-0">Create / Update Rollout Flag</h3>
                  <div>
                    <label for="ffKey" class="block text-xs font-medium mb-1">Flag Key *</label>
                    <input id="ffKey" pInputText name="ffKey" [(ngModel)]="flagForm.key" placeholder="ai_timetable_optimizer" class="w-full font-mono-code" />
                  </div>
                  <div>
                    <label for="ffName" class="block text-xs font-medium mb-1">Display Name *</label>
                    <input id="ffName" pInputText name="ffName" [(ngModel)]="flagForm.name" class="w-full" />
                  </div>
                  <div>
                    <label for="ffDesc" class="block text-xs font-medium mb-1">Description *</label>
                    <input id="ffDesc" pInputText name="ffDesc" [(ngModel)]="flagForm.description" class="w-full" />
                  </div>
                  <div class="grid grid-cols-2 gap-3">
                    <div>
                      <label for="ffRollout" class="block text-xs font-medium mb-1">Rollout %</label>
                      <input id="ffRollout" pInputText type="number" name="ffRollout" [(ngModel)]="flagForm.rolloutPercentage" class="w-full" />
                    </div>
                    <div>
                      <label for="ffPlans" class="block text-xs font-medium mb-1">Allowed Plans (CSV)</label>
                      <input id="ffPlans" pInputText name="ffPlans" [(ngModel)]="flagForm.allowedPlanCodesCsv" placeholder="GROWTH,ENTERPRISE" class="w-full" />
                    </div>
                  </div>
                  <div class="flex items-center gap-3">
                    <p-toggleswitch inputId="ffEnabled" name="ffEnabled" [(ngModel)]="flagForm.isEnabledGlobally" />
                    <label for="ffEnabled" class="text-xs font-medium">Globally Enabled</label>
                  </div>
                  <p-button type="submit" label="Save Feature Flag" icon="pi pi-flag" size="small" />
                </form>

                <div class="lg:col-span-7 space-y-3">
                  @for (f of featureFlags(); track f.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span class="font-mono-code font-semibold text-sm">{{ f.key }}</span>
                          <app-status-badge [label]="f.isEnabledGlobally ? f.rolloutPercentage + '% Rollout' : 'Disabled'" [tone]="f.isEnabledGlobally ? 'success' : 'neutral'" />
                        </div>
                        <div class="text-[var(--text-secondary)]">{{ f.description }}</div>
                        @if (f.allowedPlanCodesCsv) {
                          <div class="text-[var(--text-muted)]">Plans: {{ f.allowedPlanCodesCsv }}</div>
                        }
                      </div>
                      <p-button label="Edit" size="small" severity="secondary" [outlined]="true" (onClick)="loadFlagIntoForm(f)" />
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- MAINTENANCE MODE -->
            <p-tabpanel value="maintenance">
              <form (ngSubmit)="saveMaintenance()" class="pt-4 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-6 space-y-4 max-w-3xl">
                <div class="flex items-center justify-between">
                  <div>
                    <h3 class="text-base font-semibold m-0">Global Platform Maintenance Mode</h3>
                    <p class="text-xs text-[var(--text-muted)] m-0 mt-1">Returns HTTP 503 with Retry-After header to non-admin requests when active.</p>
                  </div>
                  <p-toggleswitch inputId="maintToggle" name="maintEnabled" [(ngModel)]="maintForm.isEnabled" />
                </div>
                <div>
                  <label for="maintTitle" class="block text-xs font-medium mb-1">Banner Title *</label>
                  <input id="maintTitle" pInputText name="maintTitle" [(ngModel)]="maintForm.title" class="w-full" />
                </div>
                <div>
                  <label for="maintMsg" class="block text-xs font-medium mb-1">Maintenance Notice *</label>
                  <textarea id="maintMsg" pTextarea rows="3" name="maintMsg" [(ngModel)]="maintForm.message" class="w-full"></textarea>
                </div>
                <div class="flex items-center gap-3">
                  <p-toggleswitch inputId="maintBypass" name="maintBypass" [(ngModel)]="maintForm.allowPlatformAdmins" />
                  <label for="maintBypass" class="text-xs font-medium">Allow Platform Super Admins to bypass maintenance</label>
                </div>
                <p-button type="submit" label="Apply Maintenance Configuration" icon="pi pi-wrench" severity="warn" size="small" />
              </form>
            </p-tabpanel>

            <!-- PLATFORM ANNOUNCEMENTS -->
            <p-tabpanel value="announcements">
              <div class="pt-4 grid grid-cols-1 lg:grid-cols-12 gap-6">
                <form (ngSubmit)="createAnnouncement()" class="lg:col-span-5 rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3 h-fit">
                  <h3 class="text-sm font-semibold m-0">Broadcast Platform Announcement</h3>
                  <div>
                    <label for="annTitle" class="block text-xs font-medium mb-1">Title *</label>
                    <input id="annTitle" pInputText name="annTitle" [(ngModel)]="annForm.title" class="w-full" />
                  </div>
                  <div>
                    <label for="annSev" class="block text-xs font-medium mb-1">Severity</label>
                    <select id="annSev" name="annSev" [(ngModel)]="annForm.severity" class="w-full px-3 py-2 rounded-lg border border-[var(--border-subtle)] bg-[var(--surface-ground)] text-xs">
                      <option value="Info">Info</option>
                      <option value="Release">Release</option>
                      <option value="Warning">Warning</option>
                      <option value="Critical">Critical</option>
                    </select>
                  </div>
                  <div>
                    <label for="annPlan" class="block text-xs font-medium mb-1">Target Plan Code (optional)</label>
                    <input id="annPlan" pInputText name="annPlan" [(ngModel)]="annForm.targetPlanCode" placeholder="STARTER / GROWTH / ENTERPRISE" class="w-full" />
                  </div>
                  <div>
                    <label for="annMsg" class="block text-xs font-medium mb-1">Message *</label>
                    <textarea id="annMsg" pTextarea rows="3" name="annMsg" [(ngModel)]="annForm.message" class="w-full"></textarea>
                  </div>
                  <p-button type="submit" label="Publish Announcement" icon="pi pi-megaphone" size="small" />
                </form>

                <div class="lg:col-span-7 space-y-3">
                  @for (a of announcements(); track a.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex items-start justify-between gap-3 text-xs">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span class="font-semibold text-sm">{{ a.title }}</span>
                          <app-status-badge [label]="a.severity" [tone]="a.severity === 'Critical' ? 'danger' : a.severity === 'Warning' ? 'warning' : 'info'" />
                        </div>
                        <div class="text-[var(--text-secondary)]">{{ a.message }}</div>
                        @if (a.targetPlanCode) {
                          <div class="text-[var(--text-muted)]">Target plan: {{ a.targetPlanCode }}</div>
                        }
                      </div>
                      <p-button icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="deleteAnnouncement(a.id)" />
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- SUPPORT TICKETS DESK -->
            <p-tabpanel value="tickets">
              <div class="pt-4 space-y-3">
                @if (tickets().length === 0) {
                  <app-empty-state title="No SaaS support tickets" description="Support escalations opened by tenant administrators appear here." />
                } @else {
                  @for (t of tickets(); track t.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span class="font-mono-code font-semibold">{{ t.ticketNumber }}</span>
                          <span class="font-semibold text-sm">{{ t.subject }}</span>
                          <app-status-badge [label]="t.status" [tone]="t.status === 'Resolved' ? 'success' : 'warning'" />
                        </div>
                        <div class="text-[var(--text-muted)]">{{ t.collegeName }} • {{ t.category }} • {{ t.priority }} • By {{ t.createdByEmail }}</div>
                      </div>
                      <div class="flex items-center gap-2">
                        <p-button label="Thread" icon="pi pi-comments" size="small" severity="secondary" [outlined]="true" (onClick)="openTicketDetail(t.id)" />
                        <p-button label="Resolve" icon="pi pi-check" size="small" severity="success" (onClick)="setTicketStatus(t.id, 'Resolved')" />
                      </div>
                    </div>
                  }
                }
              </div>
            </p-tabpanel>

            <!-- TENANT OFFBOARDING -->
            <p-tabpanel value="offboarding">
              <div class="pt-4 space-y-3">
                @if (offboarding().length === 0) {
                  <app-empty-state title="No tenant offboarding requests" description="Tenant offboarding workflows export compliance data, cancel billing, and revoke keys." />
                } @else {
                  @for (o of offboarding(); track o.id) {
                    <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3 text-xs">
                      <div class="space-y-1">
                        <div class="flex items-center gap-2">
                          <span class="font-semibold text-sm">{{ o.collegeName }}</span>
                          <app-status-badge [label]="o.status" [tone]="o.status === 'Deactivated' ? 'danger' : 'warning'" />
                        </div>
                        <div class="text-[var(--text-secondary)]">Reason: {{ o.reason }}</div>
                        <div class="text-[var(--text-muted)]">Requested by {{ o.requestedByEmail }} • Keys Revoked: {{ o.apiKeysRevoked }} • Sub Cancelled: {{ o.subscriptionCancelled }}</div>
                      </div>
                      @if (o.status === 'Requested' && canPlatformManage()) {
                        <p-button label="Execute Offboarding" icon="pi pi-power-off" severity="danger" size="small" (onClick)="executeOffboarding(o.id)" />
                      }
                    </div>
                  }
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" [visible]="!!selectedTicket()" (visibleChange)="!$event && selectedTicket.set(null)" [header]="selectedTicket()?.ticket?.subject || 'Ticket Thread'" [modal]="true" [style]="{ width: 'min(94vw, 44rem)' }">
        @if (selectedTicket(); as detail) {
          <div class="space-y-4 text-xs">
            <div class="space-y-2 max-h-64 overflow-y-auto">
              @for (m of detail.messages; track m.id) {
                <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-subtle)] p-3">
                  <div class="flex justify-between text-[var(--text-muted)] mb-1">
                    <span>{{ m.authorEmail }} ({{ m.authorRole }}) {{ m.isInternalNote ? '[Internal Note]' : '' }}</span>
                    <span>{{ m.createdAtUtc | date: 'short' }}</span>
                  </div>
                  <div class="text-[var(--text-primary)]">{{ m.body }}</div>
                </div>
              }
            </div>
            <div class="space-y-2 pt-2 border-t border-[var(--border-subtle)]">
              <textarea pTextarea rows="2" [(ngModel)]="replyBody" placeholder="Write response..." class="w-full"></textarea>
              <div class="flex items-center justify-between">
                <label class="flex items-center gap-2">
                  <input type="checkbox" [(ngModel)]="replyInternal" />
                  <span>Internal platform engineering note (hidden from tenant)</span>
                </label>
                <p-button label="Post Reply" icon="pi pi-send" size="small" (onClick)="sendReply(detail.ticket.id)" />
              </div>
            </div>
          </div>
        }
      </p-dialog>
    </div>
  `
})
export class SaasPlatformOperationsPage implements OnInit {
  private readonly api = inject(SaasPlatformApiService);
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(NotificationService);

  protected readonly loading = signal(true);
  protected readonly error = signal<{ title: string; detail: string; traceId?: string } | null>(null);
  protected readonly canPlatformManage = computed(() => this.auth.hasPermission('saas.platform.manage'));

  protected readonly colleges = signal<CollegeListItem[]>([]);
  protected readonly auditDashboard = signal<PlatformAuditDashboardDto | null>(null);
  protected readonly featureFlags = signal<PlatformFeatureFlagDto[]>([]);
  protected readonly maintenance = signal<MaintenanceStatusDto | null>(null);
  protected readonly announcements = signal<PlatformAnnouncementDto[]>([]);
  protected readonly tickets = signal<SaasSupportTicketDto[]>([]);
  protected readonly offboarding = signal<TenantOffboardingRequestDto[]>([]);
  protected readonly selectedTicket = signal<SaasSupportTicketDetailDto | null>(null);

  protected auditFilterCollegeId = '';
  protected auditSearch = '';
  protected replyBody = '';
  protected replyInternal = false;

  protected flagForm = {
    key: '',
    name: '',
    description: '',
    category: 'Experience',
    isEnabledGlobally: true,
    rolloutPercentage: 100,
    allowedPlanCodesCsv: ''
  };

  protected maintForm = {
    isEnabled: false,
    title: 'Scheduled Platform Maintenance',
    message: 'Platform upgrades are underway. Normal service will resume shortly.',
    allowPlatformAdmins: true
  };

  protected annForm = {
    title: '',
    message: '',
    severity: 'Info' as AnnouncementSeverity,
    targetPlanCode: ''
  };

  protected readonly actionBars = computed<BarDatum[]>(() =>
    (this.auditDashboard()?.topActions ?? []).map((x) => ({ label: x.label, value: x.count }))
  );

  protected readonly tenantBars = computed<BarDatum[]>(() =>
    (this.auditDashboard()?.eventsByTenant ?? []).map((x) => ({ label: x.label, value: x.count }))
  );

  ngOnInit(): void {
    void this.loadAll();
  }

  protected async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const [colRes, maint, tickets, off] = await Promise.all([
        firstValueFrom(this.saasApi.getColleges({ pageNumber: 1, pageSize: 100 })),
        firstValueFrom(this.api.getMaintenanceStatus()),
        firstValueFrom(this.api.getSupportTickets()),
        firstValueFrom(this.api.getOffboardingRequests())
      ]);
      this.colleges.set(colRes.items);
      this.maintenance.set(maint);
      this.tickets.set(tickets);
      this.offboarding.set(off);
      this.maintForm = {
        isEnabled: maint.isEnabled,
        title: maint.title,
        message: maint.message,
        allowPlatformAdmins: maint.allowPlatformAdmins
      };

      if (this.canPlatformManage()) {
        const [audit, flags, anns] = await Promise.all([
          firstValueFrom(this.api.getAuditDashboard(this.auditFilterCollegeId || null, this.auditSearch || null)),
          firstValueFrom(this.api.getFeatureFlags()),
          firstValueFrom(this.api.getAllAnnouncements())
        ]);
        this.auditDashboard.set(audit);
        this.featureFlags.set(flags);
        this.announcements.set(anns);
      }
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected async refreshAudit(): Promise<void> {
    try {
      this.auditDashboard.set(await firstValueFrom(this.api.getAuditDashboard(this.auditFilterCollegeId || null, this.auditSearch || null)));
    } catch (err) {
      this.toast.error('Audit query failed', parseApiError(err).detail);
    }
  }

  protected loadFlagIntoForm(f: PlatformFeatureFlagDto): void {
    this.flagForm = {
      key: f.key,
      name: f.name,
      description: f.description,
      category: f.category,
      isEnabledGlobally: f.isEnabledGlobally,
      rolloutPercentage: f.rolloutPercentage,
      allowedPlanCodesCsv: f.allowedPlanCodesCsv ?? ''
    };
  }

  protected async saveFeatureFlag(): Promise<void> {
    try {
      await firstValueFrom(this.api.upsertFeatureFlag({
        ...this.flagForm,
        allowedPlanCodesCsv: this.flagForm.allowedPlanCodesCsv || null
      }));
      this.toast.success('Feature flag saved', `${this.flagForm.key} updated.`);
      this.featureFlags.set(await firstValueFrom(this.api.getFeatureFlags()));
    } catch (err) {
      this.toast.error('Feature flag failed', parseApiError(err).detail);
    }
  }

  protected async saveMaintenance(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.updateMaintenanceStatus(this.maintForm));
      this.maintenance.set(res);
      this.toast.success('Maintenance updated', res.isCurrentlyInMaintenance ? 'Maintenance mode ENABLED.' : 'Maintenance mode disabled.');
    } catch (err) {
      this.toast.error('Maintenance update failed', parseApiError(err).detail);
    }
  }

  protected async createAnnouncement(): Promise<void> {
    try {
      await firstValueFrom(this.api.createAnnouncement({
        title: this.annForm.title,
        message: this.annForm.message,
        severity: this.annForm.severity,
        targetPlanCode: this.annForm.targetPlanCode || null,
        startsAtUtc: new Date().toISOString(),
        isDismissible: true,
        isActive: true
      }));
      this.annForm.title = '';
      this.annForm.message = '';
      this.toast.success('Announcement published', 'Platform broadcast saved.');
      this.announcements.set(await firstValueFrom(this.api.getAllAnnouncements()));
    } catch (err) {
      this.toast.error('Announcement failed', parseApiError(err).detail);
    }
  }

  protected async deleteAnnouncement(id: string): Promise<void> {
    try {
      await firstValueFrom(this.api.deleteAnnouncement(id));
      this.announcements.set(await firstValueFrom(this.api.getAllAnnouncements()));
    } catch (err) {
      this.toast.error('Delete failed', parseApiError(err).detail);
    }
  }

  protected async openTicketDetail(ticketId: string): Promise<void> {
    try {
      this.selectedTicket.set(await firstValueFrom(this.api.getSupportTicketDetail(ticketId)));
    } catch (err) {
      this.toast.error('Ticket load failed', parseApiError(err).detail);
    }
  }

  protected async sendReply(ticketId: string): Promise<void> {
    if (!this.replyBody.trim()) return;
    try {
      const updated = await firstValueFrom(this.api.addTicketMessage(ticketId, { body: this.replyBody, isInternalNote: this.replyInternal }));
      this.selectedTicket.set(updated);
      this.replyBody = '';
      this.replyInternal = false;
    } catch (err) {
      this.toast.error('Reply failed', parseApiError(err).detail);
    }
  }

  protected async setTicketStatus(ticketId: string, status: SaasTicketStatus): Promise<void> {
    try {
      await firstValueFrom(this.api.updateTicketStatus(ticketId, { status }));
      this.tickets.set(await firstValueFrom(this.api.getSupportTickets()));
    } catch (err) {
      this.toast.error('Status update failed', parseApiError(err).detail);
    }
  }

  protected async executeOffboarding(requestId: string): Promise<void> {
    try {
      await firstValueFrom(this.api.executeOffboarding(requestId, 'Executed from Platform Governance Control Center'));
      this.toast.success('Offboarding executed', 'Export initiated, subscription cancelled, keys & webhooks revoked.');
      this.offboarding.set(await firstValueFrom(this.api.getOffboardingRequests()));
    } catch (err) {
      this.toast.error('Offboarding failed', parseApiError(err).detail);
    }
  }
}
