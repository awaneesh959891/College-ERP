import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { SaasApiService } from '@core/saas/saas-api.service';
import { CollegeListItem, SaasDashboard } from '@core/saas/saas.models';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { InrCurrencyPipe, formatInr } from '@shared/pipes/inr-currency.pipe';

@Component({
  selector: 'app-saas-dashboard-page',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    DatePipe,
    ButtonModule,
    PageHeaderComponent,
    MetricCardComponent,
    StatusBadgeComponent,
    ErrorStateComponent,
    EmptyStateComponent,
    DonutChartComponent,
    BarChartComponent,
    InrCurrencyPipe
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Platform Control Plane"
        title="Multi-College SaaS Dashboard"
        subtitle="Real-time tenant telemetry, onboarding approvals, subscription revenue, and cross-institution activity."
      >
        <p-button
          label="Refresh"
          icon="pi pi-refresh"
          severity="secondary"
          [outlined]="true"
          size="small"
          [loading]="loading()"
          (onClick)="load()"
        />
        <p-button
          label="Directory"
          icon="pi pi-building"
          severity="secondary"
          [outlined]="true"
          size="small"
          routerLink="/saas/colleges"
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

      @if (error()) {
        <app-error-state
          title="Unable to load SaaS telemetry"
          [detail]="error()!.detail"
          [correlationId]="error()!.correlationId"
          (retry)="load()"
        />
      } @else {
        <!-- KPI Cards -->
        <section class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4" aria-label="Platform SaaS metrics">
          <app-metric-card
            label="Total Colleges"
            icon="pi pi-building"
            [loading]="loading()"
            [value]="'' + (data()?.totalColleges ?? 0)"
            [badgeLabel]="(data()?.totalCampuses ?? 0) + ' campuses'"
            badgeTone="info"
            [hint]="(data()?.totalUsersAcrossTenants ?? 0) + ' active tenant users provisioned'"
          />

          <app-metric-card
            label="Active Colleges"
            icon="pi pi-check-circle"
            [loading]="loading()"
            [value]="'' + (data()?.activeColleges ?? 0)"
            [badgeLabel]="(data()?.onboardingColleges ?? 0) + ' onboarding'"
            badgeTone="success"
            [hint]="(data()?.suspendedColleges ?? 0) + ' suspended or inactive'"
          />

          <app-metric-card
            label="Pending Approvals"
            icon="pi pi-clock"
            [loading]="loading()"
            [value]="'' + (data()?.pendingApprovals ?? 0)"
            [badgeLabel]="(data()?.pendingApprovals ?? 0) > 0 ? 'Action needed' : 'Clear'"
            [badgeTone]="(data()?.pendingApprovals ?? 0) > 0 ? 'warning' : 'success'"
            hint="Self-service registrations awaiting review"
          />

          <app-metric-card
            label="Estimated MRR"
            icon="pi pi-chart-line"
            [loading]="loading()"
            [value]="((data()?.estimatedMonthlyRecurringRevenue ?? 0) | inr:'INR':0)"
            [badgeLabel]="(data()?.activeSubscriptions ?? 0) + ' paid · ' + (data()?.trialSubscriptions ?? 0) + ' trial'"
            badgeTone="info"
            hint="Normalized monthly recurring subscription revenue"
          />
        </section>

        <!-- Charts Grid -->
        @if (data(); as d) {
          <section class="grid grid-cols-1 lg:grid-cols-3 gap-5">
            <article class="surface-card p-5 space-y-4">
              <div>
                <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Tenant Lifecycle Distribution</h2>
                <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">Breakdown across Active, Onboarding, Pending & Suspended</p>
              </div>
              <app-donut-chart [slices]="d.statusBreakdown" centerLabel="Colleges" ariaLabel="College status breakdown" />
            </article>

            <article class="surface-card p-5 space-y-4">
              <div>
                <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Subscription Plan Mix</h2>
                <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">Institutions and monthly recurring contribution by tier</p>
              </div>
              <app-bar-chart [data]="planBars()" ariaLabel="Subscription plan breakdown" />
            </article>

            <article class="surface-card p-5 space-y-4">
              <div>
                <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">6-Month Onboarding Velocity</h2>
                <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">New college tenants registered per month</p>
              </div>
              <app-bar-chart [data]="trendBars()" ariaLabel="Monthly college onboarding trend" />
            </article>
          </section>

          <!-- Pending Approvals & Activity Feed -->
          <section class="grid grid-cols-1 xl:grid-cols-2 gap-5">
            <article class="surface-card overflow-hidden">
              <div class="flex items-center justify-between px-5 py-4 border-b border-[var(--border-subtle)]">
                <div>
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Pending College Approvals</h2>
                  <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">Verify institution credentials before granting workspace access</p>
                </div>
                <a routerLink="/saas/colleges" class="text-xs font-medium text-[var(--text-brand)] no-underline hover:underline">
                  View directory →
                </a>
              </div>

              @if (d.pendingApprovalQueue.length === 0) {
                <div class="p-6">
                  <app-empty-state
                    icon="pi pi-check-circle"
                    title="All registrations reviewed"
                    description="There are currently no self-registered colleges waiting in the approval queue."
                  />
                </div>
              } @else {
                <div class="divide-y divide-[var(--border-subtle)]">
                  @for (college of d.pendingApprovalQueue; track college.id) {
                    <div class="px-5 py-3.5 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 hover:bg-[var(--surface-hover)] transition-colors">
                      <div class="min-w-0">
                        <div class="flex items-center gap-2">
                          <span class="font-medium text-sm text-[var(--text-primary)] truncate">{{ college.name }}</span>
                          <span class="text-[11px] font-mono-code px-1.5 py-0.5 rounded bg-[var(--surface-muted)] text-[var(--text-secondary)]">
                            {{ college.code }}
                          </span>
                        </div>
                        <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                          {{ college.primaryContactName }} · {{ college.primaryEmail }}
                          @if (college.city || college.country) {
                            · {{ college.city }} {{ college.country }}
                          }
                        </p>
                      </div>

                      <div class="flex items-center gap-2 shrink-0">
                        <p-button
                          label="Inspect"
                          size="small"
                          severity="secondary"
                          [text]="true"
                          (onClick)="inspect(college.id)"
                        />
                        @if (canApprove()) {
                          <p-button
                            label="Approve"
                            icon="pi pi-check"
                            size="small"
                            (onClick)="approve(college)"
                          />
                        }
                      </div>
                    </div>
                  }
                </div>
              }
            </article>

            <article class="surface-card overflow-hidden">
              <div class="flex items-center justify-between px-5 py-4 border-b border-[var(--border-subtle)]">
                <div>
                  <h2 class="text-sm font-semibold text-[var(--text-primary)] m-0">Recent Platform & Tenant Activity</h2>
                  <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">Immutable audit events recorded across all tenants</p>
                </div>
              </div>

              @if (d.recentActivity.length === 0) {
                <div class="p-6">
                  <app-empty-state
                    icon="pi pi-history"
                    title="No activity recorded yet"
                    description="Audit events will appear here as colleges are onboarded and configured."
                  />
                </div>
              } @else {
                <div class="divide-y divide-[var(--border-subtle)]">
                  @for (log of d.recentActivity; track log.id) {
                    <div class="px-5 py-3 flex items-start justify-between gap-3">
                      <div class="min-w-0">
                        <div class="flex items-center gap-2 flex-wrap">
                          <app-status-badge [label]="log.action" tone="info" />
                          <span class="text-xs font-medium text-[var(--text-primary)]">{{ log.entityName }}</span>
                        </div>
                        <p class="text-xs text-[var(--text-secondary)] mt-1 mb-0 truncate">
                          Actor: {{ log.actorId }}
                          @if (log.tenantId) {
                            · Tenant {{ log.tenantId | slice: 0 : 8 }}…
                          }
                        </p>
                      </div>
                      <span class="text-[11px] text-[var(--text-muted)] shrink-0">
                        {{ log.occurredAtUtc | date: 'short' }}
                      </span>
                    </div>
                  }
                </div>
              }
            </article>
          </section>
        }
      }
    </div>
  `
})
export class SaasDashboardPageComponent implements OnInit {
  private readonly saasApi = inject(SaasApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  protected readonly loading = signal(true);
  protected readonly data = signal<SaasDashboard | null>(null);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly canCreate = computed(() => this.auth.hasPermission('colleges.create'));
  protected readonly canApprove = computed(() => this.auth.hasPermission('colleges.approve'));

  protected readonly planBars = computed<BarDatum[]>(() =>
    (this.data()?.planBreakdown ?? []).map((p) => ({
      label: `${p.planName} (${p.planCode})`,
      value: p.collegeCount,
      subLabel: `${formatInr(Math.round(p.estimatedMonthlyRevenue), 'INR', 0)}/mo`
    }))
  );

  protected readonly trendBars = computed<BarDatum[]>(() =>
    (this.data()?.onboardingTrend ?? []).map((t) => ({
      label: t.monthLabel,
      value: t.newColleges
    }))
  );

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.saasApi.getDashboard().subscribe({
      next: (res) => {
        this.data.set(res);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(parseApiError(err));
        this.loading.set(false);
      }
    });
  }

  inspect(collegeId: string): void {
    void this.router.navigate(['/saas/colleges', collegeId]);
  }

  approve(college: CollegeListItem): void {
    this.confirm.confirm({
      header: 'Approve College Registration',
      message: `Approve and activate ${college.name} (${college.code})?`,
      icon: 'pi pi-check-circle',
      accept: () => {
        this.saasApi.approveCollege(college.id, true).subscribe({
          next: () => {
            this.messages.add({
              severity: 'success',
              summary: 'College Approved',
              detail: `${college.name} is now active.`
            });
            this.load();
          },
          error: (err) => {
            this.messages.add({ severity: 'error', summary: 'Approval Failed', detail: parseApiError(err).detail });
          }
        });
      }
    });
  }
}
