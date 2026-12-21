import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { ReportingApiService } from '@core/reporting/reporting-api.service';
import { NotificationService } from '@core/services/notification.service';
import { ReportingHubPage } from './reporting-hub.page';

describe('ReportingHubPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders role dashboard KPIs, 13-category selector, and drill-down report table', async () => {
    await TestBed.configureTestingModule({
      imports: [ReportingHubPage],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: { hasPermission: () => true, user: () => null } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue(null),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha Tech'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: ReportingApiService,
          useValue: {
            getDashboard: () =>
              of({
                persona: 'Executive / College Administrator',
                collegeName: 'Alpha Tech',
                allowedCategories: ['Admissions', 'Enrollment', 'FeeCollection', 'SubscriptionAnalytics'],
                headlineKpis: [{ label: 'Active Students', value: '420', hint: '94.2% avg attendance', tone: 'info' }],
                categoryHighlights: [],
                recentRuns: []
              }),
            queryReport: () =>
              of({
                category: 'Admissions',
                title: 'Admissions Funnel & Conversion Report',
                subtitle: 'Applicant intake & yield',
                appliedFiltersSummary: 'All records',
                generatedAtUtc: '2026-12-17T12:00:00Z',
                totalRows: 1,
                kpis: [{ label: 'Total Applications', value: '1', hint: 'Matching filters', tone: 'info' }],
                primarySeries: [
                  {
                    label: 'Enrolled',
                    value: 1,
                    subLabel: '1 apps',
                    drillDownDimension: 'Status',
                    drillDownValue: 'Enrolled',
                    colorHex: '#10b981'
                  }
                ],
                distributionSlices: [
                  { label: 'Enrolled', value: 1, subLabel: '1 apps', colorHex: '#10b981' }
                ],
                columns: ['Application #', 'Applicant', 'Status'],
                rows: [['APP-2026-001', 'Maya Lin', 'Enrolled']]
              }),
            getRuns: () => of([]),
            getDownloadLogs: () => of([]),
            getSchedules: () => of([])
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(ReportingHubPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 0));
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Executive / College Administrator');
    expect(text).toContain('Admissions Funnel & Conversion Report');
    expect(text).toContain('APP-2026-001');
  });
});
