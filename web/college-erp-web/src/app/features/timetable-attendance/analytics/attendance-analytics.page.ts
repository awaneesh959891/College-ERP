import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import { AttendanceAnalytics } from '@core/timetable-attendance/timetable-attendance.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { AttendanceCalendarComponent } from '@shared/ui/attendance-calendar/attendance-calendar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-attendance-analytics-page',
  standalone: true,
  imports: [
    CommonModule,
    ButtonModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    DonutChartComponent,
    BarChartComponent,
    AttendanceCalendarComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Insights, Shortages & Alerts"
        title="Attendance Analytics & Reports"
        subtitle="Track college-wide attendance trends, inspect the monthly calendar heatmap, evaluate shortage alerts, notify parents & export Excel reports."
      >
        <div class="flex flex-wrap items-center gap-2">
          <p-button label="Evaluate Shortages & Notify" icon="pi pi-exclamation-triangle" severity="warn" [outlined]="true" size="small" (onClick)="evaluateShortages()" />
          <p-button label="Export Excel" icon="pi pi-file-excel" size="small" (onClick)="exportReport()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAnalytics()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAnalytics()" />
      } @else if (loading() && !analytics()) {
        <app-skeleton-loader [rows]="5" />
      } @else if (analytics(); as an) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Overall Attendance"
            [value]="an.overallAttendancePercentage + '%'"
            [hint]="an.totalAttendanceMarks + ' total student marks'"
            icon="pi pi-chart-pie"
          />
          <app-metric-card
            label="Recorded Sessions"
            [value]="'' + an.totalSessions"
            [hint]="an.approvedSessions + ' approved · ' + an.pendingApprovalSessions + ' pending'"
            icon="pi pi-calendar-plus"
          />
          <app-metric-card
            label="Shortage Alerts"
            [value]="'' + an.activeShortageAlertsCount"
            [hint]="an.pendingCorrectionsCount + ' pending corrections'"
            icon="pi pi-bell"
          />
          <app-metric-card
            label="Parent Alerts Sent"
            [value]="'' + an.parentNotificationsSentCount"
            [hint]="an.absenceMarksCount + ' absences tracked'"
            icon="pi pi-envelope"
          />
        </div>

        <div class="grid grid-cols-1 xl:grid-cols-2 gap-5">
          <app-attendance-calendar [days]="an.calendarDays" title="Institutional Attendance Calendar" />

          <div class="space-y-5">
            <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
              <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Attendance Distribution</h3>
              <app-donut-chart [slices]="distributionSlices()" centerLabel="Marks" />
            </div>

            <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
              <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Subject Attendance %</h3>
              @if (subjectBars().length === 0) {
                <app-empty-state title="No subject data yet" description="Subject percentages appear once sessions are recorded." icon="pi pi-chart-bar" />
              } @else {
                <app-bar-chart [data]="subjectBars()" />
              }
            </div>
          </div>
        </div>

        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
          <div class="flex items-center justify-between">
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Active Attendance Shortage Alerts ({{ an.shortageAlerts.length }})</h3>
            <p-button label="Dispatch Pending Parent Alerts" icon="pi pi-send" severity="secondary" [outlined]="true" size="small" (onClick)="dispatchParentAlerts()" />
          </div>
          @if (an.shortageAlerts.length === 0) {
            <app-empty-state title="No active shortage alerts" description="All active students meet configured attendance thresholds." icon="pi pi-check-circle" />
          } @else {
            <div class="space-y-2.5">
              @for (alert of an.shortageAlerts; track alert.id) {
                <div class="p-3.5 rounded-xl border border-[var(--border-subtle)] flex flex-wrap items-center justify-between gap-3">
                  <div class="space-y-1">
                    <div class="flex items-center gap-2">
                      <span class="w-2.5 h-2.5 rounded-full animate-pulse" [class]="alert.severity === 'DebarmentRisk' ? 'bg-rose-500' : 'bg-amber-500'"></span>
                      <span class="text-sm font-semibold text-[var(--text-primary)]">{{ alert.studentName }} ({{ alert.studentIdNumber }})</span>
                      <app-status-badge [label]="alert.severity" [tone]="alert.severity === 'DebarmentRisk' ? 'danger' : 'warning'" />
                      @if (alert.parentNotified) {
                        <app-status-badge label="Parent Notified" tone="info" />
                      }
                    </div>
                    <div class="text-xs text-[var(--text-secondary)]">{{ alert.message }}</div>
                  </div>
                  <p-button label="Acknowledge" icon="pi pi-check" severity="secondary" [outlined]="true" size="small" (onClick)="acknowledgeAlert(alert.id)" />
                </div>
              }
            </div>
          }
        </div>
      }
    </div>
  `
})
export class AttendanceAnalyticsPage implements OnInit {
  private readonly api = inject(TimetableAttendanceApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly toast = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly analytics = signal<AttendanceAnalytics | null>(null);

  protected readonly distributionSlices = computed<ChartSlice[]>(() => {
    const an = this.analytics();
    if (!an) return [];
    const present = Math.max(0, an.totalAttendanceMarks - an.absenceMarksCount - an.lateMarksCount);
    return [
      { label: 'Present / Excused', count: present, colorToken: '#10b981' },
      { label: 'Late', count: an.lateMarksCount, colorToken: '#f59e0b' },
      { label: 'Absent', count: an.absenceMarksCount, colorToken: '#f43f5e' }
    ];
  });

  protected readonly subjectBars = computed<BarDatum[]>(() =>
    (this.analytics()?.bySubject ?? []).map((s) => ({
      label: `${s.subjectCode} · ${s.subjectName}`,
      value: s.attendancePercentage,
      subLabel: `${s.sessionsCount} sessions`
    }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAnalytics();
  }

  async loadAnalytics(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await firstValueFrom(this.api.getAnalytics(this.context.selectedCollegeId()));
      this.analytics.set(res);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async evaluateShortages(): Promise<void> {
    const alerts = await firstValueFrom(
      this.api.evaluateShortageAlerts({ collegeId: this.context.selectedCollegeId(), notifyParents: true })
    );
    this.toast.success('Shortages Evaluated', `${alerts.length} active alert(s) evaluated & parents notified.`);
    await this.loadAnalytics();
  }

  async acknowledgeAlert(alertId: string): Promise<void> {
    await firstValueFrom(this.api.acknowledgeShortageAlert(alertId, this.context.selectedCollegeId()));
    await this.loadAnalytics();
  }

  async dispatchParentAlerts(): Promise<void> {
    const res = await firstValueFrom(this.api.notifyParents(this.context.selectedCollegeId(), null));
    this.toast.success('Parents Notified', `${res.notificationsDispatched} guardian message(s) queued.`);
    await this.loadAnalytics();
  }

  async exportReport(): Promise<void> {
    const blob = await firstValueFrom(this.api.exportReport(this.context.selectedCollegeId()));
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'attendance-analytics-report.xlsx';
    a.click();
    URL.revokeObjectURL(url);
  }
}
