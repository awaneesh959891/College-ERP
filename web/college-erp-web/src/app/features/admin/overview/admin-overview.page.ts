import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AcademicCalendarEvent, AdminOverview, CollegeNotice } from '@core/admin/admin.models';
import { parseApiError } from '@core/http/problem-details.util';
import { ApiError } from '@core/models/api-error.model';
import { ChartSlice } from '@core/saas/saas.models';
import { PageHeaderComponent } from '@shared/ui/page-header/page-header.component';
import { CollegeContextBarComponent } from '@shared/ui/admin-context/college-context-bar.component';
import { MetricCardComponent } from '@shared/ui/metric-card/metric-card.component';
import { BarChartComponent, BarDatum } from '@shared/ui/charts/bar-chart.component';
import { DonutChartComponent } from '@shared/ui/charts/donut-chart.component';
import { StatusBadgeComponent } from '@shared/ui/status-badge/status-badge.component';
import { ErrorStateComponent } from '@shared/ui/error-state/error-state.component';
import { EmptyStateComponent } from '@shared/ui/empty-state/empty-state.component';

interface QuickAdminCard {
  title: string;
  description: string;
  route: string;
  icon: string;
  tag: string;
}

@Component({
  selector: 'app-admin-overview-page',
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
    StatusBadgeComponent,
    ErrorStateComponent,
    EmptyStateComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6 animate-page-enter">
      <app-page-header
        title="College Administration Control Center"
        subtitle="Unified institutional structure, academic calendars, facilities, notices, document templates, and approval workflows."
      >
        <div page-actions class="flex items-center gap-2">
          <p-button
            label="Refresh"
            icon="pi pi-refresh"
            severity="secondary"
            [outlined]="true"
            size="small"
            [loading]="loading()"
            (onClick)="loadAll()"
           />
        </div>
      </app-page-header>

      <app-college-context-bar (collegeChanged)="loadAll()" />

      @if (error()) {
        <app-error-state
          [title]="error()!.title"
          [detail]="error()!.detail"
          [correlationId]="error()!.correlationId"
          (retry)="loadAll()"
        />
      } @else {
        <!-- KPI Cards -->
        <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <app-metric-card
            label="Departments & Programs"
            [value]="overview() ? overview()!.departmentCount + ' / ' + overview()!.programCount : '—'"
            hint="Academic units & degree tracks"
            icon="pi pi-sitemap"
            [loading]="loading()"
          />
          <app-metric-card
            label="Courses, Branches & Subjects"
            [value]="overview() ? overview()!.courseCount + ' / ' + overview()!.branchCount + ' / ' + overview()!.subjectCount : '—'"
            hint="Configured curriculum catalog"
            icon="pi pi-book"
            [loading]="loading()"
          />
          <app-metric-card
            label="Campuses, Blocks & Rooms"
            [value]="overview() ? overview()!.campusCount + ' / ' + overview()!.buildingCount + ' / ' + overview()!.classroomCount : '—'"
            hint="Physical infrastructure inventory"
            icon="pi pi-building"
            [loading]="loading()"
          />
          <app-metric-card
            label="Active Academic Term"
            [value]="overview()?.currentSemesterName || overview()?.currentAcademicYearName || 'Not set'"
            [hint]="overview()?.currentAcademicYearName ? 'Year: ' + overview()!.currentAcademicYearName : 'Configure year & semester'"
            icon="pi pi-calendar"
            [badgeLabel]="overview()?.currentSemesterName ? 'Current' : 'Setup'"
            [badgeTone]="overview()?.currentSemesterName ? 'success' : 'warning'"
            [loading]="loading()"
          />
        </div>

        <!-- Analytics Charts -->
        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="surface-card p-5 space-y-4">
            <div class="flex items-center justify-between">
              <div>
                <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                  Academic Catalog Footprint
                </h2>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  Entity volume across structure and curriculum tiers
                </p>
              </div>
              <app-status-badge [label]="(overview()?.sectionCount ?? 0) + ' sections'" tone="info" />
            </div>
            <app-bar-chart [data]="structureBars()" ariaLabel="Academic catalog breakdown" />
          </section>

          <section class="surface-card p-5 space-y-4">
            <div class="flex items-center justify-between">
              <div>
                <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
                  Operations & Governance Mix
                </h2>
                <p class="text-xs text-[var(--text-secondary)] m-0">
                  Calendar items, published notices, templates, and workflows
                </p>
              </div>
              <app-status-badge
                [label]="(overview()?.configuredWorkingDaysCount ?? 0) + ' working days'"
                tone="success"
              />
            </div>
            <app-donut-chart
              [slices]="governanceSlices()"
              centerLabel="Items"
              ariaLabel="Governance distribution"
            />
          </section>
        </div>

        <!-- Configuration Modules -->
        <section class="space-y-3">
          <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">
            Administration Modules
          </h2>
          <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
            @for (card of quickCards; track card.route) {
              <a
                [routerLink]="card.route"
                class="surface-card surface-card-interactive p-5 no-underline flex flex-col justify-between gap-4 group"
              >
                <div class="flex items-start justify-between gap-3">
                  <span
                    class="w-10 h-10 rounded-xl flex items-center justify-center bg-[var(--surface-muted)] text-[var(--text-brand)] group-hover:scale-105 transition-transform"
                  >
                    <i [class]="card.icon" class="text-base"></i>
                  </span>
                  <app-status-badge [label]="card.tag" tone="neutral" />
                </div>
                <div>
                  <h3 class="text-sm font-semibold text-[var(--text-primary)] m-0">{{ card.title }}</h3>
                  <p class="text-xs text-[var(--text-secondary)] mt-1 mb-0">{{ card.description }}</p>
                </div>
                <span class="text-xs font-medium text-[var(--text-brand)] inline-flex items-center gap-1">
                  Open workspace <i class="pi pi-arrow-right text-[10px]"></i>
                </span>
              </a>
            }
          </div>
        </section>

        <!-- Latest Notices & Upcoming Calendar Events -->
        <div class="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <section class="surface-card p-5 space-y-4">
            <div class="flex items-center justify-between">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Recent College Notices</h2>
              <a routerLink="/admin/governance" class="text-xs font-medium text-[var(--text-brand)] no-underline">
                Manage notices
              </a>
            </div>
            @if (recentNotices().length === 0) {
              <app-empty-state
                title="No notices posted"
                description="Publish announcements, circulars, and exam bulletins from Governance."
                icon="pi pi-megaphone"
              />
            } @else {
              <div class="space-y-2.5">
                @for (notice of recentNotices(); track notice.id) {
                  <div class="rounded-lg border border-[var(--border-subtle)] p-3 flex items-start justify-between gap-3">
                    <div class="min-w-0">
                      <div class="flex items-center gap-2">
                        @if (notice.isPinned) {
                          <i class="pi pi-thumbtack text-xs text-amber-500" title="Pinned notice"></i>
                        }
                        <p class="text-sm font-medium text-[var(--text-primary)] m-0 truncate">{{ notice.title }}</p>
                      </div>
                      <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0 line-clamp-1">
                        {{ notice.content }}
                      </p>
                    </div>
                    <app-status-badge
                      [label]="notice.priority"
                      [tone]="notice.priority === 'Urgent' || notice.priority === 'High' ? 'danger' : 'info'"
                    />
                  </div>
                }
              </div>
            }
          </section>

          <section class="surface-card p-5 space-y-4">
            <div class="flex items-center justify-between">
              <h2 class="text-base font-semibold text-[var(--text-primary)] m-0">Academic Calendar Highlights</h2>
              <a routerLink="/admin/calendar" class="text-xs font-medium text-[var(--text-brand)] no-underline">
                View schedule
              </a>
            </div>
            @if (upcomingEvents().length === 0) {
              <app-empty-state
                title="No calendar events scheduled"
                description="Add academic year milestones, exams, and deadlines in Academic Calendar."
                icon="pi pi-calendar-clock"
              />
            } @else {
              <div class="space-y-2.5">
                @for (evt of upcomingEvents(); track evt.id) {
                  <div class="rounded-lg border border-[var(--border-subtle)] p-3 flex items-center justify-between gap-3">
                    <div class="min-w-0">
                      <p class="text-sm font-medium text-[var(--text-primary)] m-0 truncate">{{ evt.title }}</p>
                      <p class="text-xs text-[var(--text-secondary)] mt-0.5 mb-0">
                        {{ evt.startDate }}{{ evt.endDate ? ' to ' + evt.endDate : '' }} · {{ evt.academicYearName }}
                      </p>
                    </div>
                    <app-status-badge [label]="evt.eventType" tone="neutral" />
                  </div>
                }
              </div>
            }
          </section>
        </div>
      }
    </div>
  `
})
export class AdminOverviewPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly context = inject(AdminCollegeContextService);

  protected readonly overview = signal<AdminOverview | null>(null);
  protected readonly recentNotices = signal<CollegeNotice[]>([]);
  protected readonly upcomingEvents = signal<AcademicCalendarEvent[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly quickCards: QuickAdminCard[] = [
    {
      title: 'Academic Structure',
      description: 'Configure Departments, Programs, Courses, and Branches with bulk CSV & Excel.',
      route: '/admin/structure',
      icon: 'pi pi-sitemap',
      tag: '4 Entities'
    },
    {
      title: 'Curriculum & Sections',
      description: 'Maintain Subjects, credits, passing rules, Sections, advisors, and assigned rooms.',
      route: '/admin/curriculum',
      icon: 'pi pi-book',
      tag: 'Subjects & Batches'
    },
    {
      title: 'Campuses & Facilities',
      description: 'Manage Campuses, Buildings/Blocks, Classrooms, AV equipment, and seating capacities.',
      route: '/admin/facilities',
      icon: 'pi pi-building',
      tag: 'Infrastructure'
    },
    {
      title: 'Academic Calendar & Schedule',
      description: 'Set Academic Years, Semesters, 7-day Working Schedules, Holidays, and Events.',
      route: '/admin/calendar',
      icon: 'pi pi-calendar',
      tag: 'Timelines'
    },
    {
      title: 'Governance, Notices & Settings',
      description: 'Publish College Notices, version Document Templates, Approval Workflows & Settings.',
      route: '/admin/governance',
      icon: 'pi pi-shield',
      tag: 'Policies'
    },
    {
      title: 'College Profile & Branding',
      description: 'Edit institutional identity, accreditation, contact metadata, and custom branding.',
      route: '/college/workspace',
      icon: 'pi pi-id-card',
      tag: 'Profile'
    }
  ];

  protected readonly structureBars = computed<BarDatum[]>(() => {
    const ov = this.overview();
    if (!ov) return [];
    return [
      { label: 'Departments', value: ov.departmentCount },
      { label: 'Programs', value: ov.programCount },
      { label: 'Courses', value: ov.courseCount },
      { label: 'Branches', value: ov.branchCount },
      { label: 'Subjects', value: ov.subjectCount },
      { label: 'Sections', value: ov.sectionCount }
    ];
  });

  protected readonly governanceSlices = computed<ChartSlice[]>(() => {
    const ov = this.overview();
    if (!ov) return [];
    return [
      { label: 'Holidays', count: ov.holidayCount, colorToken: '#6366f1' },
      { label: 'Calendar Events', count: ov.calendarEventCount, colorToken: '#0ea5e9' },
      { label: 'Published Notices', count: ov.publishedNoticeCount, colorToken: '#10b981' },
      { label: 'Templates', count: ov.documentTemplateCount, colorToken: '#f59e0b' },
      { label: 'Workflows', count: ov.activeWorkflowCount, colorToken: '#8b5cf6' }
    ];
  });

  ngOnInit(): void {
    void this.context.ensureInitialized().then(() => this.loadAll());
  }

  async loadAll(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const collegeId = this.context.selectedCollegeId();

    try {
      const [ov, noticesRes, eventsRes] = await Promise.all([
        firstValueFrom(this.adminApi.getOverview(collegeId)),
        firstValueFrom(
          this.adminApi.getNotices({
            pageNumber: 1,
            pageSize: 4,
            sortDirection: 'desc',
            collegeId
          })
        ),
        firstValueFrom(
          this.adminApi.getCalendarEvents({
            pageNumber: 1,
            pageSize: 4,
            sortBy: 'startdate',
            sortDirection: 'asc',
            collegeId
          })
        )
      ]);

      this.overview.set(ov);
      this.recentNotices.set(noticesRes.items);
      this.upcomingEvents.set(eventsRes.items);
    } catch (err) {
      this.error.set(parseApiError(err));
    } finally {
      this.loading.set(false);
    }
  }
}
