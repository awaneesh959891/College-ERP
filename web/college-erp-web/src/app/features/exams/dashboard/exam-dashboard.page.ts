import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { ExamAnalytics, ExamCycleListItem } from '@core/exams/exams.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-exam-dashboard-page',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ButtonModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    DonutChartComponent,
    BarChartComponent,
    StatusBadgeComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Examinations & Result Analytics"
        title="Examination Control Dashboard"
        subtitle="Monitor exam cycles, pass percentages, grade distributions, hall tickets, pending revaluations & open backlogs."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/exams/setup" class="no-underline">
            <p-button label="Exam Setup & Halls" icon="pi pi-cog" severity="secondary" [outlined]="true" size="small" />
          </a>
          <a routerLink="/exams/marks-results" class="no-underline">
            <p-button label="Marks & Publishing" icon="pi pi-check-square" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Export Excel" icon="pi pi-file-excel" size="small" (onClick)="exportReport()" />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state [title]="error()!.title" [detail]="error()!.detail" [correlationId]="error()!.correlationId" (retry)="loadAll()" />
      } @else if (loading() && !analytics()) {
        <app-skeleton-loader [rows]="5" />
      } @else if (analytics(); as an) {
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Exam Cycles"
            [value]="'' + an.totalExamCycles"
            [hint]="an.publishedCyclesCount + ' published · ' + an.scheduledSlotsCount + ' exam slots'"
            icon="pi pi-file-edit"
          />
          <app-metric-card
            label="Overall Pass Rate"
            [value]="an.overallPassPercentage + '%'"
            [hint]="'Average CGPA ' + an.averageCgpa"
            icon="pi pi-verified"
          />
          <app-metric-card
            label="Hall Tickets Issued"
            [value]="'' + an.hallTicketsIssuedCount"
            [hint]="an.questionBankCount + ' question bank items'"
            icon="pi pi-id-card"
          />
          <app-metric-card
            label="Revaluations & Backlogs"
            [value]="'' + an.openBacklogsCount"
            [hint]="an.pendingRevaluationsCount + ' pending revaluations'"
            icon="pi pi-exclamation-circle"
          />
        </div>

        <div class="grid grid-cols-1 xl:grid-cols-2 gap-5">
          <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Published Grade Distribution</h3>
            @if (gradeSlices().length === 0) {
              <app-empty-state title="No published grades yet" description="Publish exam results to inspect grade distributions." icon="pi pi-chart-pie" />
            } @else {
              <app-donut-chart [slices]="gradeSlices()" centerLabel="Marks" />
            }
          </div>

          <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
            <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Subject Pass Percentage</h3>
            @if (subjectBars().length === 0) {
              <app-empty-state title="No subject results yet" description="Subject pass metrics appear after publishing exam cycles." icon="pi pi-chart-bar" />
            } @else {
              <app-bar-chart [data]="subjectBars()" />
            }
          </div>
        </div>

        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
          <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">Recent Examination Cycles ({{ cycles().length }})</h3>
          @if (cycles().length === 0) {
            <app-empty-state title="No examination cycles configured" description="Head to Exam Setup & Halls to create a grading system, exam type, and cycle." icon="pi pi-calendar-plus" />
          } @else {
            <div class="space-y-2.5">
              @for (c of cycles(); track c.id) {
                <div class="p-3.5 rounded-xl border border-[var(--border-subtle)] flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <div class="flex items-center gap-2">
                      <span class="text-xs font-mono text-[var(--text-muted)]">{{ c.code }}</span>
                      <span class="text-sm font-semibold text-[var(--text-primary)]">{{ c.name }}</span>
                      <app-status-badge [label]="c.status" [tone]="statusTone(c.status)" />
                      @if (c.currentResultVersion > 0) {
                        <app-status-badge [label]="'Result v' + c.currentResultVersion" tone="info" />
                      }
                    </div>
                    <div class="text-xs text-[var(--text-muted)] mt-0.5">
                      {{ c.courseName }} · {{ c.semesterName }} · {{ c.examTypeName }} · {{ c.startDate }} → {{ c.endDate }}
                    </div>
                  </div>
                  <div class="text-xs font-mono text-[var(--text-secondary)]">
                    {{ c.slotCount }} slots · {{ c.hallTicketsCount }} hall tickets
                  </div>
                </div>
              }
            </div>
          }
        </div>
      }
    </div>
  `
})
export class ExamDashboardPage implements OnInit {
  private readonly api = inject(ExamsApiService);
  private readonly context = inject(AdminCollegeContextService);

  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly analytics = signal<ExamAnalytics | null>(null);
  protected readonly cycles = signal<ExamCycleListItem[]>([]);

  protected readonly gradeSlices = computed<ChartSlice[]>(() => {
    const palette = ['#10b981', '#3b82f6', '#6366f1', '#8b5cf6', '#f59e0b', '#f43f5e', '#64748b'];
    return (this.analytics()?.gradeDistribution ?? []).map((g, i) => ({
      label: `Grade ${g.letterGrade}`,
      count: g.count,
      colorToken: palette[i % palette.length]
    }));
  });

  protected readonly subjectBars = computed<BarDatum[]>(() =>
    (this.analytics()?.bySubject ?? []).map((s) => ({
      label: `${s.subjectCode} · ${s.subjectName}`,
      value: s.passPercentage,
      subLabel: `Avg ${s.averagePercentage}% (${s.totalAppeared})`
    }))
  );

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [an, cyc] = await Promise.all([
        firstValueFrom(this.api.getAnalytics(collegeId)),
        firstValueFrom(this.api.getExamCycles({ collegeId, pageSize: 20 }))
      ]);
      this.analytics.set(an);
      this.cycles.set(cyc.items);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async exportReport(): Promise<void> {
    const blob = await firstValueFrom(this.api.exportAnalytics(this.context.selectedCollegeId()));
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'exam-results-analytics.xlsx';
    a.click();
    URL.revokeObjectURL(url);
  }

  protected statusTone(status: string): BadgeTone {
    switch (status) {
      case 'Published':
        return 'success';
      case 'Verified':
      case 'MarksEntry':
        return 'info';
      case 'Scheduled':
      case 'InProgress':
        return 'warning';
      default:
        return 'neutral';
    }
  }
}
