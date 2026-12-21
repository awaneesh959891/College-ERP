import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { HostelManagementPage } from './hostel-management.page';

describe('HostelManagementPage', () => {
  let fixture: ComponentFixture<HostelManagementPage>;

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
      imports: [HostelManagementPage],
      providers: [
        provideRouter([]),
        {
          provide: CampusApiService,
          useValue: {
            getHostelBuildings: vi.fn().mockReturnValue(of([])),
            getHostelRooms: vi.fn().mockReturnValue(of([])),
            getHostelAllocations: vi.fn().mockReturnValue(of([])),
            getHostelVisitors: vi.fn().mockReturnValue(of([])),
            getHostelMovements: vi.fn().mockReturnValue(of([])),
            getHostelComplaints: vi.fn().mockReturnValue(of([])),
            getHostelReport: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalBuildings: 2,
                totalRooms: 40,
                totalBeds: 80,
                occupiedBeds: 64,
                availableBeds: 16,
                occupancyRatePercent: 80,
                openComplaintsCount: 3,
                activeVisitorsCount: 4,
                monthlyFeeBillingTotal: 384000,
                buildings: []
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

    fixture = TestBed.createComponent(HostelManagementPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders hostel occupancy metrics and resident tabs', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Hostel Buildings, Bed Allocations & Resident Safety');
    expect(text).toContain('80%');
    expect(text).toContain('3 open');
  });
});
