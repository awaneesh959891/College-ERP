import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { HrPlacementApiService } from '@core/hr-placement/hr-placement-api.service';
import { NotificationService } from '@core/services/notification.service';
import { HrPayrollPage } from './hr-payroll.page';

describe('HrPayrollPage', () => {
  let fixture: ComponentFixture<HrPayrollPage>;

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
      imports: [HrPayrollPage],
      providers: [
        provideRouter([]),
        {
          provide: HrPlacementApiService,
          useValue: {
            getPayrollConfig: vi.fn().mockReturnValue(
              of({
                id: 'cfg-1',
                currencyCode: 'INR',
                payFrequency: 'Monthly',
                standardWorkingDaysPerMonth: 30,
                payDayOfMonth: 28,
                autoDeductUnpaidLeave: true,
                isActive: true
              })
            ),
            getStatutoryRules: vi.fn().mockReturnValue(of([])),
            getSalaryStructures: vi.fn().mockReturnValue(of([])),
            getPayrollRuns: vi.fn().mockReturnValue(of([])),
            getPayslips: vi.fn().mockReturnValue(of([])),
            getReimbursements: vi.fn().mockReturnValue(of([])),
            getEmployees: vi.fn().mockReturnValue(of([]))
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

    fixture = TestBed.createComponent(HrPayrollPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders payroll configuration metrics and configurable statutory section', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Payroll, Statutory Rules, Payslips & Reimbursements');
    expect(text).toContain('INR');
  });
});
