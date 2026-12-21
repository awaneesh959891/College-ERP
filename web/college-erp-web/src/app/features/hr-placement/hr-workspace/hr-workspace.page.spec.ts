import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { HrPlacementApiService } from '@core/hr-placement/hr-placement-api.service';
import { NotificationService } from '@core/services/notification.service';
import { HrWorkspacePage } from './hr-workspace.page';

describe('HrWorkspacePage', () => {
  let fixture: ComponentFixture<HrWorkspacePage>;

  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HrWorkspacePage],
      providers: [
        provideRouter([]),
        {
          provide: HrPlacementApiService,
          useValue: {
            getDepartmentsSummary: vi.fn().mockReturnValue(of([])),
            getDesignations: vi.fn().mockReturnValue(of([])),
            getEmployees: vi.fn().mockReturnValue(of([])),
            getLeavePolicies: vi.fn().mockReturnValue(of([])),
            getLeaveRequests: vi.fn().mockReturnValue(of([])),
            getAttendance: vi.fn().mockReturnValue(of([])),
            getExitRequests: vi.fn().mockReturnValue(of([])),
            getHrReport: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalEmployees: 42,
                activeEmployees: 38,
                onboardingEmployees: 2,
                onNoticeOrExited: 2,
                pendingLeaveRequests: 3,
                openExitRequests: 1,
                pendingReimbursements: 4,
                monthlyPayrollRunTotal: 195000,
                byDepartment: [],
                employees: []
              })
            )
          }
        },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue(null),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: AuthService,
          useValue: { hasPermission: vi.fn().mockReturnValue(true) }
        },
        {
          provide: NotificationService,
          useValue: { success: vi.fn(), error: vi.fn(), warn: vi.fn() }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(HrWorkspacePage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders HR KPI summary cards and employee workspace tabs', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Employees, Onboarding, Leave Approvals & Exits');
    expect(text).toContain('38 / 42');
    expect(text).toContain('195000');
  });
});
