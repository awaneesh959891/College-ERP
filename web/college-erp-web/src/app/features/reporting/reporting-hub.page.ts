import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TabsModule } from 'primeng/tabs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ReportingApiService } from '@core/reporting/reporting-api.service';
import {
  ReportCategory,
  ReportDataResultDto,
  ReportDownloadLogDto,
  ReportExecutionRecordDto,
  ReportExportFormat,
  ReportScheduleFrequency,
  RoleDashboardDto,
  ScheduledReportDto
} from '@core/reporting/reporting.models';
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
import { BadgeTone, StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';

@Component({
  selector: 'app-reporting-hub-page',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TabsModule,
    CollegeContextBarComponent,
    BarChartComponent,
    DonutChartComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MetricCardComponent,
    PageHeaderComponent,
    SkeletonLoaderComponent,
    StatusBadgeComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-fade-in">
      <app-page-header
        eyebrow="Enterprise Intelligence"
        title="Centralized Reporting & Analytics"
        subtitle="Role-based dashboards, interactive drill-down visualizations, custom filters, PDF/Excel exports, and background scheduled reports across all 13 ERP modules."
        icon="pi pi-chart-bar"
      >
        <div headerActions class="flex flex-wrap items-center gap-2">
          @if (canExport()) {
            <p-button label="Export PDF" icon="pi pi-file-pdf" size="small" [loading]="exporting()" (onClick)="exportCurrent('Pdf', false)" />
            <p-button label="Export Excel" icon="pi pi-file-excel" size="small" [outlined]="true" [loading]="exporting()" (onClick)="exportCurrent('Excel', false)" />
            <p-button label="Queue Background" icon="pi pi-clock" size="small" [outlined]="true" [loading]="exporting()" (onClick)="exportCurrent('Excel', true)" />
          }
          @if (canSchedule()) {
            <p-button label="Schedule Report" icon="pi pi-calendar-plus" size="small" [outlined]="true" (onClick)="scheduleDialogOpen = true" />
          }
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="onCollegeChanged()" />

      @if (error(); as err) {
        <app-error-state [title]="err.title" [detail]="err.detail" [correlationId]="err.traceId" (retry)="loadAll()" />
      } @else if (loading() && !dashboard()) {
        <app-skeleton-loader preset="kpi-grid" />
      } @else if (dashboard(); as dash) {
        <!-- Persona Banner -->
        <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 flex flex-wrap items-center justify-between gap-3">
          <div>
            <div class="text-xs text-[var(--text-muted)]">Role Persona Dashboard &bull; {{ dash.collegeName }}</div>
            <div class="text-sm font-semibold">{{ dash.persona }}</div>
          </div>
          <div class="flex flex-wrap gap-1.5">
            @for (cat of dash.allowedCategories; track cat) {
              <button
                type="button"
                (click)="selectCategory(cat)"
                class="px-2.5 py-1 rounded-lg text-xs font-medium border transition-colors cursor-pointer"
                [class]="
                  selectedCategory() === cat
                    ? 'border-[var(--brand-primary)] bg-[var(--brand-primary)] text-white'
                    : 'border-[var(--border-subtle)] bg-[var(--surface-subtle)] text-[var(--text-secondary)] hover:bg-[var(--surface-hover)]'
                "
              >
                {{ formatCategoryLabel(cat) }}
              </button>
            }
          </div>
        </div>

        <!-- Headline KPIs -->
        <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
          @for (kpi of dash.headlineKpis; track kpi.label) {
            <app-metric-card
              [label]="kpi.label"
              [value]="kpi.value"
              [hint]="kpi.hint || ''"
              icon="pi pi-chart-line"
              [badgeTone]="toneMap(kpi.tone)"
            />
          }
        </div>

        <p-tabs [value]="activeTab()" (valueChange)="activeTab.set($any($event))">
          <p-tablist>
            <p-tab value="explorer">Interactive Explorer & Drill-Down</p-tab>
            <p-tab value="history">Report History & Downloads ({{ runs().length }})</p-tab>
            <p-tab value="schedules">Scheduled Reports ({{ schedules().length }})</p-tab>
          </p-tablist>

          <p-tabpanels>
            <!-- Interactive Explorer -->
            <p-tabpanel value="explorer">
              <div class="space-y-6 pt-3">
                <!-- Filter Controls -->
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 items-end">
                  <div>
                    <label for="rptFromDate" class="block text-xs font-medium mb-1">From Date</label>
                    <input id="rptFromDate" pInputText type="date" [(ngModel)]="fromDate" class="w-full" />
                  </div>
                  <div>
                    <label for="rptToDate" class="block text-xs font-medium mb-1">To Date</label>
                    <input id="rptToDate" pInputText type="date" [(ngModel)]="toDate" class="w-full" />
                  </div>
                  <div>
                    <label for="rptStatusInput" class="block text-xs font-medium mb-1">Status Filter</label>
                    <input id="rptStatusInput" pInputText [(ngModel)]="statusFilter" placeholder="e.g. Active / Enrolled" class="w-full" />
                  </div>
                  <div>
                    <label for="rptSearchInput" class="block text-xs font-medium mb-1">Keyword Filter</label>
                    <input id="rptSearchInput" pInputText [(ngModel)]="searchText" placeholder="Name, ID, receipt..." class="w-full" />
                  </div>
                  <div class="flex items-center gap-2">
                    <p-button label="Apply Filters" icon="pi pi-filter" size="small" [loading]="queryLoading()" (onClick)="runQuery()" />
                    @if (drillDownValue()) {
                      <p-button label="Clear Drill" icon="pi pi-times" size="small" severity="secondary" [outlined]="true" (onClick)="clearDrillDown()" />
                    }
                  </div>
                </div>

                @if (reportData(); as rpt) {
                  <!-- Report KPIs -->
                  <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                    @for (rk of rpt.kpis; track rk.label) {
                      <div class="rounded-xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4">
                        <div class="text-xs text-[var(--text-muted)]">{{ rk.label }}</div>
                        <div class="text-xl font-bold mt-1">{{ rk.value }}</div>
                        @if (rk.hint) {
                          <div class="text-[11px] text-[var(--text-secondary)] mt-0.5">{{ rk.hint }}</div>
                        }
                      </div>
                    }
                  </div>

                  <!-- Drill-Down Charts -->
                  <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                      <div class="flex items-center justify-between">
                        <h3 class="text-sm font-semibold m-0">{{ rpt.title }} &mdash; Breakdown</h3>
                        <span class="text-[11px] text-[var(--text-muted)]">Click a pill below chart to drill down</span>
                      </div>
                      @if (barChartData().length === 0) {
                        <app-empty-state title="No series data" description="Adjust date or keyword filters to visualize series." />
                      } @else {
                        <app-bar-chart [data]="barChartData()" [ariaLabel]="rpt.title" />
                        <div class="flex flex-wrap gap-1.5 pt-2 border-t border-[var(--border-subtle)]">
                          @for (pt of rpt.primarySeries; track pt.label) {
                            @if (pt.drillDownDimension && pt.drillDownValue) {
                              <button
                                type="button"
                                (click)="applyDrillDown(pt.drillDownDimension!, pt.drillDownValue!)"
                                class="px-2.5 py-1 rounded-md border border-[var(--border-subtle)] bg-[var(--surface-subtle)] hover:bg-[var(--surface-hover)] text-[11px] cursor-pointer"
                              >
                                Drill: {{ pt.label }} ({{ pt.value }})
                              </button>
                            }
                          }
                        </div>
                      }
                    </div>

                    <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-4">
                      <h3 class="text-sm font-semibold m-0">Distribution Share</h3>
                      @if (donutSlices().length === 0) {
                        <app-empty-state title="No distribution slices" description="No categorical distribution available for current filter." />
                      } @else {
                        <app-donut-chart [slices]="donutSlices()" centerLabel="Total" [ariaLabel]="rpt.title + ' distribution'" />
                      }
                    </div>
                  </div>

                  <!-- Tabular Preview -->
                  <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <h3 class="text-sm font-semibold m-0">{{ rpt.title }} ({{ rpt.totalRows }} rows)</h3>
                        <div class="text-xs text-[var(--text-muted)]">{{ rpt.appliedFiltersSummary }}</div>
                      </div>
                      <span class="text-[11px] font-mono-code text-[var(--text-muted)]">{{ rpt.generatedAtUtc | date: 'medium' }}</span>
                    </div>

                    @if (rpt.rows.length === 0) {
                      <app-empty-state title="No matching records" description="Try widening your date range or clearing the drill-down filter." />
                    } @else {
                      <div class="overflow-x-auto">
                        <table class="w-full text-left border-collapse text-xs">
                          <thead>
                            <tr class="border-b border-[var(--border-subtle)] text-[var(--text-muted)]">
                              @for (col of rpt.columns; track col) {
                                <th class="py-2 pr-3 whitespace-nowrap">{{ col }}</th>
                              }
                            </tr>
                          </thead>
                          <tbody>
                            @for (row of rpt.rows; track $index) {
                              <tr class="border-b border-[var(--border-subtle)]/60">
                                @for (cell of row; track $index) {
                                  <td class="py-2 pr-3 whitespace-nowrap">{{ cell }}</td>
                                }
                              </tr>
                            }
                          </tbody>
                        </table>
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>

            <!-- Report History & Download Logs -->
            <p-tabpanel value="history">
              <div class="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-3">
                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-semibold m-0">Generated & Queued Report Runs</h3>
                    @if (canSchedule()) {
                      <p-button label="Process Queue Now" icon="pi pi-play" size="small" [outlined]="true" (onClick)="processQueueNow()" />
                    }
                  </div>
                  @if (runs().length === 0) {
                    <app-empty-state title="No report runs yet" description="Export PDF, Excel, or queue a background report to populate history." />
                  } @else {
                    <div class="space-y-2.5 max-h-96 overflow-y-auto">
                      @for (r of runs(); track r.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs flex flex-wrap items-center justify-between gap-2">
                          <div>
                            <div class="flex items-center gap-2">
                              <span class="font-mono-code font-semibold">{{ r.reportCode }}</span>
                              <app-status-badge [label]="r.format" tone="info" />
                              <app-status-badge [label]="r.status" [tone]="statusTone(r.status)" />
                            </div>
                            <div class="font-medium mt-1">{{ r.title }}</div>
                            <div class="text-[11px] text-[var(--text-muted)]">
                              {{ r.rowCount }} rows &bull; {{ r.downloadCount }} download(s) &bull; {{ r.requestedByEmail }}
                            </div>
                          </div>
                          @if (r.status === 'Completed' && canExport()) {
                            <p-button label="Download" icon="pi pi-download" size="small" [outlined]="true" (onClick)="downloadRun(r)" />
                          }
                        </div>
                      }
                    </div>
                  }
                </div>

                <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-5 space-y-3">
                  <h3 class="text-sm font-semibold m-0">Report Download Tracking Log</h3>
                  @if (downloadLogs().length === 0) {
                    <app-empty-state title="No downloads tracked yet" description="Every PDF, Excel, and CSV download is audited here." />
                  } @else {
                    <div class="space-y-2 max-h-96 overflow-y-auto">
                      @for (dl of downloadLogs(); track dl.id) {
                        <div class="rounded-xl border border-[var(--border-subtle)] p-3 text-xs space-y-0.5">
                          <div class="flex items-center justify-between">
                            <span class="font-mono-code font-semibold">{{ dl.reportCode }} ({{ dl.format }})</span>
                            <span class="text-[11px] text-[var(--text-muted)]">{{ dl.downloadedAtUtc | date: 'short' }}</span>
                          </div>
                          <div class="text-[var(--text-secondary)]">By {{ dl.downloadedByEmail }} &bull; Category: {{ dl.category }}</div>
                        </div>
                      }
                    </div>
                  }
                </div>
              </div>
            </p-tabpanel>

            <!-- Scheduled Reports -->
            <p-tabpanel value="schedules">
              <div class="pt-3 space-y-4">
                <div class="flex items-center justify-between">
                  <h3 class="text-sm font-semibold m-0">Automated Scheduled Reports</h3>
                  @if (canSchedule()) {
                    <p-button label="New Scheduled Report" icon="pi pi-plus" size="small" (onClick)="scheduleDialogOpen = true" />
                  }
                </div>
                @if (schedules().length === 0) {
                  <app-empty-state title="No scheduled reports configured" description="Configure daily, weekly, or monthly PDF/Excel generation schedules." />
                } @else {
                  <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                    @for (s of schedules(); track s.id) {
                      <div class="rounded-2xl border border-[var(--border-subtle)] bg-[var(--surface-card)] p-4 text-xs space-y-2.5">
                        <div class="flex items-center justify-between">
                          <div>
                            <span class="font-mono-code font-semibold">{{ s.code }}</span>
                            <div class="text-sm font-semibold">{{ s.name }}</div>
                          </div>
                          <app-status-badge [label]="s.isActive ? 'Active' : 'Paused'" [tone]="s.isActive ? 'success' : 'neutral'" />
                        </div>
                        <div class="text-[var(--text-muted)]">
                          {{ s.category }} &bull; {{ s.format }} &bull; {{ s.frequency }} &bull; Runs: {{ s.runCount }}
                        </div>
                        <div class="text-[11px] text-[var(--text-secondary)]">Next Run: {{ s.nextRunAtUtc | date: 'medium' }} &bull; Recipients: {{ s.recipientsCsv }}</div>
                        @if (canSchedule()) {
                          <div class="flex items-center gap-2 pt-1">
                            <p-button label="Run Now" icon="pi pi-play" size="small" [outlined]="true" (onClick)="runScheduleNow(s)" />
                            <p-button [label]="s.isActive ? 'Pause' : 'Resume'" size="small" [text]="true" (onClick)="toggleSchedule(s)" />
                          </div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </p-tabpanel>
          </p-tabpanels>
        </p-tabs>
      }

      <!-- Schedule Report Dialog -->
      <p-dialog appendTo="body" [maximizable]="true" [dismissableMask]="true" header="Configure Scheduled Report" [(visible)]="scheduleDialogOpen" [modal]="true" [style]="{ width: '32rem' }">
        <div class="space-y-3 text-sm">
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label for="schCodeInput" class="block text-xs font-medium mb-1">Schedule Code</label>
              <input id="schCodeInput" pInputText [(ngModel)]="schCode" class="w-full" />
            </div>
            <div>
              <span class="block text-xs font-medium mb-1">Category</span>
              <p-select [options]="allCategories" [(ngModel)]="schCategory" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="schNameInput" class="block text-xs font-medium mb-1">Report Name</label>
            <input id="schNameInput" pInputText [(ngModel)]="schName" class="w-full" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <span class="block text-xs font-medium mb-1">Export Format</span>
              <p-select [options]="['Pdf', 'Excel', 'Csv']" [(ngModel)]="schFormat" styleClass="w-full" />
            </div>
            <div>
              <span class="block text-xs font-medium mb-1">Frequency</span>
              <p-select [options]="['Daily', 'Weekly', 'Monthly']" [(ngModel)]="schFrequency" styleClass="w-full" />
            </div>
          </div>
          <div>
            <label for="schRecipientsInput" class="block text-xs font-medium mb-1">Recipients (comma-separated emails)</label>
            <input id="schRecipientsInput" pInputText [(ngModel)]="schRecipients" class="w-full" />
          </div>
        </div>
        <ng-template #footer>
          <p-button label="Cancel" [text]="true" (onClick)="scheduleDialogOpen = false" />
          <p-button label="Save Schedule" icon="pi pi-check" [loading]="exporting()" (onClick)="saveSchedule()" />
        </ng-template>
      </p-dialog>
    </div>
  `
})
export class ReportingHubPage implements OnInit {
  private readonly api = inject(ReportingApiService);
  private readonly collegeContext = inject(AdminCollegeContextService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(NotificationService);

  protected readonly loading = signal(false);
  protected readonly queryLoading = signal(false);
  protected readonly exporting = signal(false);
  protected readonly error = signal<ApiError | null>(null);
  protected readonly dashboard = signal<RoleDashboardDto | null>(null);
  protected readonly reportData = signal<ReportDataResultDto | null>(null);
  protected readonly runs = signal<ReportExecutionRecordDto[]>([]);
  protected readonly downloadLogs = signal<ReportDownloadLogDto[]>([]);
  protected readonly schedules = signal<ScheduledReportDto[]>([]);
  protected readonly activeTab = signal('explorer');
  protected readonly selectedCategory = signal<ReportCategory>('Admissions');
  protected readonly drillDownDimension = signal<string | null>(null);
  protected readonly drillDownValue = signal<string | null>(null);

  protected readonly canExport = computed(() => this.auth.hasPermission('reporting.export'));
  protected readonly canSchedule = computed(() => this.auth.hasPermission('reporting.schedule'));

  protected readonly allCategories: ReportCategory[] = [
    'Admissions', 'Enrollment', 'Attendance', 'AcademicPerformance', 'ExaminationResults',
    'FeeCollection', 'OutstandingDues', 'FacultyWorkload', 'LibraryUsage',
    'HostelOccupancy', 'TransportUtilization', 'PlacementStatistics', 'SubscriptionAnalytics'
  ];

  protected fromDate = '';
  protected toDate = '';
  protected statusFilter = '';
  protected searchText = '';

  protected scheduleDialogOpen = false;
  protected schCode = 'WEEKLY_DUES';
  protected schName = 'Weekly Outstanding Dues Digest';
  protected schCategory: ReportCategory = 'OutstandingDues';
  protected schFormat: ReportExportFormat = 'Pdf';
  protected schFrequency: ReportScheduleFrequency = 'Weekly';
  protected schRecipients = 'finance@college.edu';

  protected readonly barChartData = computed<BarDatum[]>(() =>
    (this.reportData()?.primarySeries ?? []).map((p) => ({
      label: p.label,
      value: p.value,
      subLabel: p.subLabel ?? undefined
    }))
  );

  protected readonly donutSlices = computed<ChartSlice[]>(() =>
    (this.reportData()?.distributionSlices ?? []).map((s, idx) => ({
      label: s.label,
      count: Number(s.value),
      colorToken: s.colorHex || ['#2563eb', '#10b981', '#f59e0b', '#8b5cf6', '#ef4444'][idx % 5]
    }))
  );

  ngOnInit(): void {
    void this.loadAll();
  }

  protected onCollegeChanged(): void {
    void this.loadAll();
  }

  protected async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      const [dash, runs, logs, schedules] = await Promise.all([
        firstValueFrom(this.api.getDashboard(collegeId)),
        firstValueFrom(this.api.getRuns(collegeId)),
        firstValueFrom(this.api.getDownloadLogs(collegeId)),
        firstValueFrom(this.api.getSchedules(collegeId))
      ]);
      this.dashboard.set(dash);
      this.runs.set(runs);
      this.downloadLogs.set(logs);
      this.schedules.set(schedules);
      if (dash.allowedCategories.length > 0 && !dash.allowedCategories.includes(this.selectedCategory())) {
        this.selectedCategory.set(dash.allowedCategories[0]);
      }
      await this.runQuery();
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }

  protected selectCategory(cat: ReportCategory): void {
    this.selectedCategory.set(cat);
    this.drillDownDimension.set(null);
    this.drillDownValue.set(null);
    void this.runQuery();
  }

  protected applyDrillDown(dimension: string, value: string): void {
    this.drillDownDimension.set(dimension);
    this.drillDownValue.set(value);
    void this.runQuery();
  }

  protected clearDrillDown(): void {
    this.drillDownDimension.set(null);
    this.drillDownValue.set(null);
    void this.runQuery();
  }

  protected async runQuery(): Promise<void> {
    this.queryLoading.set(true);
    try {
      const res = await firstValueFrom(
        this.api.queryReport({
          collegeId: this.collegeContext.selectedCollegeId(),
          category: this.selectedCategory(),
          fromDateUtc: this.fromDate ? new Date(this.fromDate).toISOString() : null,
          toDateUtc: this.toDate ? new Date(this.toDate + 'T23:59:59Z').toISOString() : null,
          statusFilter: this.statusFilter || null,
          searchText: this.searchText || null,
          drillDownDimension: this.drillDownDimension(),
          drillDownValue: this.drillDownValue()
        })
      );
      this.reportData.set(res);
    } catch (err) {
      this.toast.error('Query failed', parseApiError(err).detail);
    } finally {
      this.queryLoading.set(false);
    }
  }

  protected async exportCurrent(format: ReportExportFormat, runInBackground: boolean): Promise<void> {
    this.exporting.set(true);
    const collegeId = this.collegeContext.selectedCollegeId();
    try {
      const run = await firstValueFrom(
        this.api.generateRun({
          collegeId,
          category: this.selectedCategory(),
          format,
          runInBackground,
          fromDateUtc: this.fromDate ? new Date(this.fromDate).toISOString() : null,
          toDateUtc: this.toDate ? new Date(this.toDate + 'T23:59:59Z').toISOString() : null,
          statusFilter: this.statusFilter || null,
          searchText: this.searchText || null,
          drillDownDimension: this.drillDownDimension(),
          drillDownValue: this.drillDownValue()
        })
      );
      this.toast.success(
        runInBackground ? 'Report queued' : 'Report ready',
        `${run.reportCode} (${run.status})`
      );
      if (!runInBackground && run.status === 'Completed') {
        await this.downloadRun(run);
      } else {
        await this.refreshHistory();
      }
    } catch (err) {
      this.toast.error('Export failed', parseApiError(err).detail);
    } finally {
      this.exporting.set(false);
    }
  }

  protected async downloadRun(run: ReportExecutionRecordDto): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.downloadRun(run.id, this.collegeContext.selectedCollegeId()));
      if (typeof window !== 'undefined') {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = run.fileName || `${run.reportCode}.bin`;
        a.click();
        window.URL.revokeObjectURL(url);
      }
      await this.refreshHistory();
    } catch (err) {
      this.toast.error('Download failed', parseApiError(err).detail);
    }
  }

  protected async processQueueNow(): Promise<void> {
    try {
      const res = await firstValueFrom(this.api.processQueue(this.collegeContext.selectedCollegeId()));
      this.toast.success('Queue processed', `${res.queuedRunsProcessed} runs, ${res.dueSchedulesExecuted} schedules`);
      await this.refreshHistory();
    } catch (err) {
      this.toast.error('Queue processing failed', parseApiError(err).detail);
    }
  }

  protected async saveSchedule(): Promise<void> {
    if (!this.schCode.trim() || !this.schName.trim() || !this.schRecipients.trim()) return;
    this.exporting.set(true);
    try {
      await firstValueFrom(
        this.api.upsertSchedule({
          collegeId: this.collegeContext.selectedCollegeId(),
          code: this.schCode,
          name: this.schName,
          category: this.schCategory,
          format: this.schFormat,
          frequency: this.schFrequency,
          recipientsCsv: this.schRecipients,
          isActive: true
        })
      );
      this.scheduleDialogOpen = false;
      this.toast.success('Schedule saved', this.schName);
      this.schedules.set(await firstValueFrom(this.api.getSchedules(this.collegeContext.selectedCollegeId())));
    } catch (err) {
      this.toast.error('Save failed', parseApiError(err).detail);
    } finally {
      this.exporting.set(false);
    }
  }

  protected async toggleSchedule(s: ScheduledReportDto): Promise<void> {
    await firstValueFrom(this.api.toggleSchedule(s.id, !s.isActive, this.collegeContext.selectedCollegeId()));
    this.schedules.set(await firstValueFrom(this.api.getSchedules(this.collegeContext.selectedCollegeId())));
  }

  protected async runScheduleNow(s: ScheduledReportDto): Promise<void> {
    const run = await firstValueFrom(this.api.runScheduleNow(s.id, this.collegeContext.selectedCollegeId()));
    this.toast.success('Scheduled report generated', run.reportCode);
    await this.refreshHistory();
    this.schedules.set(await firstValueFrom(this.api.getSchedules(this.collegeContext.selectedCollegeId())));
  }

  private async refreshHistory(): Promise<void> {
    const cid = this.collegeContext.selectedCollegeId();
    const [runs, logs] = await Promise.all([
      firstValueFrom(this.api.getRuns(cid)),
      firstValueFrom(this.api.getDownloadLogs(cid))
    ]);
    this.runs.set(runs);
    this.downloadLogs.set(logs);
  }

  protected formatCategoryLabel(cat: ReportCategory): string {
    return cat.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  protected toneMap(tone: string): BadgeTone {
    switch (tone) {
      case 'success':
      case 'warning':
      case 'danger':
      case 'info':
        return tone;
      default:
        return 'neutral';
    }
  }

  protected statusTone(status: string): BadgeTone {
    switch (status) {
      case 'Completed':
        return 'success';
      case 'Failed':
        return 'danger';
      case 'Processing':
        return 'warning';
      default:
        return 'info';
    }
  }
}
