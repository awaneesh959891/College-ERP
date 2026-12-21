import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { HrPlacementApiService } from '@core/hr-placement/hr-placement-api.service';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { PlacementPortalPage } from './placement-portal.page';

describe('PlacementPortalPage', () => {
  let fixture: ComponentFixture<PlacementPortalPage>;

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
      imports: [PlacementPortalPage],
      providers: [
        provideRouter([]),
        {
          provide: HrPlacementApiService,
          useValue: {
            getCompanies: vi.fn().mockReturnValue(of([])),
            getDrives: vi.fn().mockReturnValue(of([])),
            getResumes: vi.fn().mockReturnValue(of([])),
            getApplications: vi.fn().mockReturnValue(of([])),
            getInterviews: vi.fn().mockReturnValue(of([])),
            getOfferLetters: vi.fn().mockReturnValue(of([])),
            getInternships: vi.fn().mockReturnValue(of([])),
            getAlumniPlacements: vi.fn().mockReturnValue(of([])),
            getPlacementStatistics: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalCompanies: 18,
                openDrivesCount: 6,
                totalApplications: 210,
                offersIssuedCount: 72,
                offersAcceptedCount: 64,
                placementRatePercent: 86.5,
                averagePackageCtc: 98500,
                highestPackageCtc: 165000,
                activeInternshipsCount: 34,
                alumniRecordsCount: 120,
                byCompany: []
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

    fixture = TestBed.createComponent(PlacementPortalPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders placement statistics cards and hiring sections', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Companies, Placement Drives, Offers, Internships & Alumni');
    expect(text).toContain('86.5%');
    expect(text).toContain('98500 / 165000');
  });
});
