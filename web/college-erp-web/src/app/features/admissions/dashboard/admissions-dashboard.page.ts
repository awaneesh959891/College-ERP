import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AdmissionsApiService } from '@core/admissions/admissions-api.service';
import { AdmissionCycle, AdmissionReport } from '@core/admissions/admissions.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-admissions-dashboard-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    SelectModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    BarChartComponent,
    DonutChartComponent,
    StatusBadgeComponent,
    ErrorStateComponent,
    EmptyStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="Admissions & Enrollment Analytics"
        subtitle="Real-time funnel telemetry, course quota fill rates, fee collections, and reservation mix."
      >
        <div page-actions class="flex flex-wrap items-center gap-2">
          <label for="rep-cycle" class="sr-only">Filter by cycle</label>
          <p-select
            inputId="rep-cycle"
            [options]="cycles()"
            optionLabel="title"
            optionValue="id"
            [(ngModel)]="selectedCycleId"
            (ngModelChange)="loadReport()"
            [showClear]="true"
            placeholder="All Admission Cycles"
            styleClass="w-56 text-xs"
          />
          <p-button label="Export Report" icon="pi pi-file-excel" severity="secondary" [outlined]="true" size="small" (onClick)="exportReport()" />
          <a routerLink="/admissions/portal" target="_blank" class="no-underline">
            <p-button label="Public Portal" icon="pi pi-external-link" severity="secondary" [outlined]="true" size="small" />
          </a>
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadReport()" />
      } @else {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Total Applications"
            [value]="report() ? '' + report()!.totalApplications : '—'"
            [hint]="report() ? report()!.eligibleCount + ' eligible candidates' : ''"
            icon="pi pi-file-edit"
            [loading]="loading()"
          />
          <app-metric-card
            label="Seats Allocated / Waitlisted"
            [value]="report() ? report()!.allocatedSeatsCount + ' / ' + report()!.waitlistedCount : '—'"
            hint="Category-matched seat engine"
            icon="pi pi-th-large"
            [loading]="loading()"
          />
          <app-metric-card
            label="Enrolled Students"
            [value]="report() ? '' + report()!.enrolledCount : '—'"
            [hint]="report() ? report()!.approvedCount + ' approved / offered' : ''"
            icon="pi pi-id-card"
            badgeLabel="Active"
            badgeTone="success"
            [loading]="loading()"
          />
          <app-metric-card
            label="Fees Collected"
            [value]="report() ? ((totalCollected() | number: '1.0-0') ?? '0') : '—'"
            [hint]="report() ? 'App: ' + report()!.totalApplicationFeesCollected + ' · Adm: ' + report()!.totalAdmissionFeesCollected : ''"
            icon="pi pi-wallet"
            [loading]="loading()"
          />
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Admission Funnel Breakdown</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Applications grouped across workflow stages</p>
            </div>
            <app-bar-chart [data]="funnelBars()" ariaLabel="Admission funnel stages" />
          </section>

          <section class="surface-card p-5 space-y-4">
            <div>
              <h2 class="text-base font-semibold m-0">Reservation Category Distribution</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Applicant share across reservation categories</p>
            </div>
            @if (categorySlices().length === 0) {
              <app-empty-state title="No category telemetry yet" description="Submit or import applications to view category breakdown." icon="pi pi-chart-pie" />
            } @else {
              <app-donut-chart [slices]="categorySlices()" centerLabel="Applicants" ariaLabel="Category breakdown" />
            }
          </section>
        </div>

        <!-- Course Breakdown Table -->
        <section class="surface-card p-5 space-y-4">
          <div class="flex items-center justify-between flex-wrap gap-2">
            <div>
              <h2 class="text-base font-semibold m-0">Course Quota & Fill Rate Report</h2>
              <p class="text-xs text-[var(--text-secondary)] m-0">Applicants vs configured reservation quota seats and finalized enrollments</p>
            </div>
            <div class="flex gap-2">
              <a routerLink="/admissions/applications" class="no-underline">
                <p-button label="Review Applications" icon="pi pi-arrow-right" size="small" />
              </a>
            </div>
          </div>

          <div class="overflow-x-auto">
            <table class="w-full text-sm border-collapse">
              <thead>
                <tr class="border-b border-[var(--border-subtle)] text-left text-xs uppercase text-[var(--text-muted)]">
                  <th class="py-2.5 pr-4">Course</th>
                  <th class="py-2.5 px-3">Applicants</th>
                  <th class="py-2.5 px-3">Quota Seats</th>
                  <th class="py-2.5 px-3">Allocated</th>
                  <th class="py-2.5 px-3">Waitlisted</th>
                  <th class="py-2.5 pl-3">Enrolled</th>
                </tr>
              </thead>
              <tbody>
                @for (row of report()?.courseBreakdown ?? []; track row.courseId) {
                  <tr class="border-b border-[var(--border-subtle)]">
                    <td class="py-2.5 pr-4">
                      <span class="font-mono-code text-xs text-[var(--text-muted)] mr-1.5">{{ row.courseCode }}</span>
                      <span class="font-medium">{{ row.courseName }}</span>
                    </td>
                    <td class="py-2.5 px-3">{{ row.totalApplicants }}</td>
                    <td class="py-2.5 px-3">{{ row.totalSeats }}</td>
                    <td class="py-2.5 px-3"><app-status-badge [label]="'' + row.allocatedSeats" tone="info" /></td>
                    <td class="py-2.5 px-3">{{ row.waitlistedCount }}</td>
                    <td class="py-2.5 pl-3"><app-status-badge [label]="'' + row.enrolledCount" tone="success" /></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
    </div>
  `
})
export class AdmissionsDashboardPage implements OnInit {
  private readonly admissionsApi = inject(AdmissionsApiService);
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notifications = inject(NotificationService);

  protected readonly cycles = signal<AdmissionCycle[]>([]);
  protected selectedCycleId: string | null = null;
  protected readonly report = signal<AdmissionReport | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly totalCollected = computed(() => {
    const r = this.report();
    return r ? r.totalApplicationFeesCollected + r.totalAdmissionFeesCollected : 0;
  });

  protected readonly funnelBars = computed<BarDatum[]>(() =>
    (this.report()?.funnelByStage ?? []).map((x) => ({ label: x.label, value: x.count }))
  );

  protected readonly categorySlices = computed<ChartSlice[]>(() => {
    const palette = ['#6366f1', '#0ea5e9', '#10b981', '#f59e0b', '#ec4899', '#8b5cf6', '#14b8a6', '#f43f5e'];
    return (this.report()?.categoryDistribution ?? []).map((c, idx) => ({
      label: c.category,
      count: c.count,
      colorToken: palette[idx % palette.length]
    }));
  });

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.onCollegeChanged());
  }

  async onCollegeChanged(): Promise<void> {
    try {
      this.cycles.set(await firstValueFrom(this.admissionsApi.getCycles(this.context.selectedCollegeId())));
      this.selectedCycleId = null;
    } catch {
      this.cycles.set([]);
    }
    await this.loadReport();
  }

  async loadReport(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.report.set(
        await firstValueFrom(this.admissionsApi.getReport(this.context.selectedCollegeId(), this.selectedCycleId))
      );
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async exportReport(): Promise<void> {
    try {
      const blob = await firstValueFrom(
        this.admissionsApi.exportReport(this.context.selectedCollegeId(), this.selectedCycleId)
      );
      this.adminApi.downloadBlob(blob, 'admission-report.xlsx');
    } catch (err) {
      this.notifications.error('Export failed', parseApiError(err).detail);
    }
  }
}
