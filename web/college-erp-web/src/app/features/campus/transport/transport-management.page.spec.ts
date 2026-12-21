import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { TransportManagementPage } from './transport-management.page';

describe('TransportManagementPage', () => {
  let fixture: ComponentFixture<TransportManagementPage>;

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
      imports: [TransportManagementPage],
      providers: [
        provideRouter([]),
        {
          provide: CampusApiService,
          useValue: {
            getTransportDrivers: vi.fn().mockReturnValue(of([])),
            getTransportVehicles: vi.fn().mockReturnValue(of([])),
            getTransportRoutes: vi.fn().mockReturnValue(of([])),
            getTransportAssignments: vi.fn().mockReturnValue(of([])),
            getTransportTrips: vi.fn().mockReturnValue(of([])),
            getVehicleMaintenances: vi.fn().mockReturnValue(of([])),
            getLiveFleetTelemetry: vi.fn().mockReturnValue(of([])),
            getTransportReport: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalVehicles: 8,
                activeVehicles: 7,
                totalDrivers: 9,
                totalRoutes: 5,
                activeStudentPasses: 142,
                openMaintenanceCount: 1,
                scheduledTripsCount: 10,
                monthlyTransportFeeTotal: 312400,
                routes: []
              })
            )
          }
        },
        {
          provide: StudentsApiService,
          useValue: { getStudents: vi.fn().mockReturnValue(of({ items: [] })) }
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

    fixture = TestBed.createComponent(TransportManagementPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders transport fleet summary cards and GPS/route sections', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Fleet, Routes, Student Passes & Live GPS');
    expect(text).toContain('7 / 8');
    expect(text).toContain('142');
  });
});
