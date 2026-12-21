import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { parseApiError } from '@core/http/problem-details.util';
import { LmsApiService } from '@core/lms/lms-api.service';
import { LmsAnalytics } from '@core/lms/lms.models';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { NotificationService } from '@core/services/notification.service';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { SkeletonLoaderComponent } from '@shared/ui/skeleton-loader/skeleton-loader.component';

@Component({
  selector: 'app-lms-analytics-page',
  standalone: true,
  imports: [
    CommonModule,
    RouterLink,
    ButtonModule,
    PageHeaderComponent,
    CollegeContextBarComponent,
    MetricCardComponent,
    BarChartComponent,
    DonutChartComponent,
    SkeletonLoaderComponent,
    EmptyStateComponent,
    ErrorStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        eyebrow="Learning Telemetry & Outcomes"
        title="LMS Learning Analytics"
        subtitle="Track course completions, average assessment scores, pending assignment grading, discussion activity, and issued completion certificates."
      >
        <div class="flex flex-wrap items-center gap-2">
          <a routerLink="/lms/catalog" class="no-underline">
            <p-button label="Course Catalog" icon="pi pi-book" severity="secondary" [outlined]="true" size="small" />
          </a>
          <p-button label="Export Excel" icon="pi pi-file-excel" size="small" (onClick)="exportExcel()" />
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
            label="LMS Courses"
            [value]="'' + an.totalCourses"
            [hint]="an.publishedCourses + ' published · ' + an.totalEnrollments + ' active enrollments'"
            icon="pi pi-book"
          />
          <app-metric-card
            label="Average Completion"
            [value]="an.averageCompletionPercent + '%'"
            [hint]="an.certificatesIssuedCount + ' completion certificates issued'"
            icon="pi pi-chart-line"
          />
          <app-metric-card
            label="Quiz Pass Rate"
            [value]="an.quizPassRatePercent + '%'"
            [hint]="an.totalQuizAttempts + ' total quiz attempts'"
            icon="pi pi-verified"
          />
          <app-metric-card
            label="Grading & Forums"
            [value]="'' + an.pendingGradingCount"
            [hint]="an.pendingGradingCount + ' awaiting grading · ' + an.discussionThreadsCount + ' discussions'"
            icon="pi pi-comments"
          />
        </div>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
            <h2 class="text-sm font-semibold m-0">Course Completion Rates</h2>
            <app-bar-chart [data]="courseCompletionBars()" ariaLabel="Course completion rates" />
          </section>

          <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
            <h2 class="text-sm font-semibold m-0">Enrollment Distribution</h2>
            <app-donut-chart [slices]="enrollmentSlices()" ariaLabel="Enrollment distribution" />
          </section>
        </div>

        <section class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 shadow-xs space-y-4">
          <h2 class="text-sm font-semibold m-0">Top Learner Progress</h2>
          @if (an.topLearners.length === 0) {
            <app-empty-state title="No learner telemetry yet" description="Learner progress and scores appear here once students enroll and complete lessons." />
          } @else {
            <div class="overflow-x-auto">
              <table class="w-full text-sm text-left border-collapse">
                <thead>
                  <tr class="border-b border-[var(--border-subtle)] text-xs uppercase text-[var(--text-muted)]">
                    <th class="py-2 pr-4">Student</th>
                    <th class="py-2 pr-4 text-right">Lessons Done</th>
                    <th class="py-2 pr-4 text-right">Completion %</th>
                    <th class="py-2 pr-4 text-right">Assignment Avg</th>
                    <th class="py-2 text-right">Quiz Avg</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-[var(--border-subtle)]">
                  @for (lr of an.topLearners; track lr.id) {
                    <tr>
                      <td class="py-2.5 pr-4 font-medium">{{ lr.studentName }} <span class="font-mono-code text-xs text-[var(--text-muted)]">({{ lr.studentIdNumber }})</span></td>
                      <td class="py-2.5 pr-4 text-right font-mono-code">{{ lr.completedLessonsCount }}</td>
                      <td class="py-2.5 pr-4 text-right font-mono-code font-semibold">{{ lr.completionPercent }}%</td>
                      <td class="py-2.5 pr-4 text-right font-mono-code">{{ lr.averageAssignmentPercent }}%</td>
                      <td class="py-2.5 text-right font-mono-code">{{ lr.averageQuizPercent }}%</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      }
    </div>
  `
})
export class LmsAnalyticsPage implements OnInit {
  private readonly api = inject(LmsApiService);
  private readonly context = inject(AdminCollegeContextService);
  private readonly notify = inject(NotificationService);

  protected readonly analytics = signal<LmsAnalytics | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly courseCompletionBars = computed<BarDatum[]>(() =>
    (this.analytics()?.byCourse ?? []).map((c) => ({
      label: `${c.courseCode} · ${c.courseTitle}`,
      value: c.averageCompletionPercent,
      subLabel: `${c.enrolledCount} enrolled`
    }))
  );

  protected readonly enrollmentSlices = computed<ChartSlice[]>(() => {
    const palette = ['#4f46e5', '#10b981', '#0ea5e9', '#f59e0b', '#8b5cf6'];
    return (this.analytics()?.byCourse ?? []).map((c, idx) => ({
      label: c.courseCode,
      count: Math.max(1, c.enrolledCount),
      colorToken: palette[idx % palette.length]
    }));
  });

  async ngOnInit(): Promise<void> {
    await this.context.ensureInitialized();
    await this.loadAll();
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const data = await firstValueFrom(this.api.getAnalytics(this.context.selectedCollegeId()));
      this.analytics.set(data);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  async exportExcel(): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.exportAnalytics(this.context.selectedCollegeId()));
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'lms-learning-analytics.xlsx';
      a.click();
      URL.revokeObjectURL(url);
      this.notify.success('LMS analytics exported');
    } catch (err) {
      this.notify.error('Export failed', parseApiError(err).detail);
    }
  }
}
