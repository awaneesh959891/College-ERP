import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { CampusApiService } from '@core/campus/campus-api.service';
import { NotificationService } from '@core/services/notification.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { LibraryManagementPage } from './library-management.page';

describe('LibraryManagementPage', () => {
  let fixture: ComponentFixture<LibraryManagementPage>;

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
      imports: [LibraryManagementPage],
      providers: [
        provideRouter([]),
        {
          provide: CampusApiService,
          useValue: {
            getLibraryBooks: vi.fn().mockReturnValue(of([])),
            getLibraryIssues: vi.fn().mockReturnValue(of([])),
            getLibraryReservations: vi.fn().mockReturnValue(of([])),
            getLibraryReport: vi.fn().mockReturnValue(
              of({
                collegeName: 'Alpha University',
                totalTitles: 12,
                totalCopies: 30,
                availableCopies: 25,
                activeIssuesCount: 5,
                overdueIssuesCount: 1,
                activeReservationsCount: 2,
                totalLatePenaltiesAssessed: 150,
                topTitles: []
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

    fixture = TestBed.createComponent(LibraryManagementPage);
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r, 20));
    fixture.detectChanges();
  });

  it('renders library KPI report cards and catalog tabs', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Library Catalog, Circulation & Reservations');
    expect(text).toContain('Total Catalog Titles');
    expect(text).toContain('25 / 30');
  });
});
