import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { LmsApiService } from '@core/lms/lms-api.service';
import { LmsCatalogPage } from './lms-catalog.page';

describe('LmsCatalogPage', () => {
  let fixture: ComponentFixture<LmsCatalogPage>;

  beforeEach(async () => {
    const mockApi = {
      getCourses: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'crs-1',
              code: 'CS501-LMS',
              title: 'Graph Algorithms Studio',
              subtitle: 'Sequential video + quiz track',
              instructorName: 'Dr. Dijkstra',
              status: 'Published',
              accessPolicy: 'SequentialModules',
              requireSequentialProgress: true,
              certificateEnabled: true,
              coverColorTheme: 'indigo',
              modulesCount: 3,
              lessonsCount: 12,
              enrolledCount: 45,
              isEnrolledByCurrentStudent: true,
              currentStudentCompletionPercent: 65
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 40,
          totalPages: 1
        })
      )
    };

    const mockContext = {
      ensureInitialized: vi.fn().mockResolvedValue(undefined),
      selectedCollegeId: vi.fn().mockReturnValue('col-1'),
      selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
      colleges: vi.fn().mockReturnValue([{ id: 'col-1', name: 'Alpha University', code: 'ALP' }]),
      isPlatformScope: vi.fn().mockReturnValue(false),
      selectCollege: vi.fn(),
      loading: vi.fn().mockReturnValue(false)
    };

    const mockAuth = {
      hasPermission: vi.fn().mockImplementation((perm: string) => perm === 'lms.learn' || perm === 'lms.read')
    };

    await TestBed.configureTestingModule({
      imports: [LmsCatalogPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: LmsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext },
        { provide: AuthService, useValue: mockAuth }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LmsCatalogPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders LMS course card with progress percentage and instructor', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('Course Catalog & Learning Hub');
    expect(html).toContain('Graph Algorithms Studio');
    expect(html).toContain('Dr. Dijkstra');
    expect(html).toContain('65%');
  });
});
