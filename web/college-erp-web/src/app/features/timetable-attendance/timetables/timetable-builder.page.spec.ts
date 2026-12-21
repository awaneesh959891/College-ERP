import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import { TimetableBuilderPage } from './timetable-builder.page';

describe('TimetableBuilderPage', () => {
  let fixture: ComponentFixture<TimetableBuilderPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockTtApi = {
      getSchedules: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'sched-1',
              tenantId: 'col-1',
              code: 'TT-2026-0001',
              title: 'CSE Sem 1 Sec A',
              academicYearId: 'ay-1',
              academicYearName: '2026-27',
              semesterId: 'sem-1',
              semesterName: 'Semester 1',
              courseId: 'crs-1',
              courseName: 'B.Tech CS',
              effectiveFrom: '2026-08-01',
              currentVersionNumber: 1,
              status: 'Published',
              entryCount: 1,
              totalWeeklyHours: 2
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 50,
          totalPages: 1
        })
      ),
      getScheduleDetail: vi.fn().mockReturnValue(
        of({
          id: 'sched-1',
          tenantId: 'col-1',
          code: 'TT-2026-0001',
          title: 'CSE Sem 1 Sec A',
          academicYearId: 'ay-1',
          academicYearName: '2026-27',
          semesterId: 'sem-1',
          semesterName: 'Semester 1',
          courseId: 'crs-1',
          courseName: 'B.Tech CS',
          effectiveFrom: '2026-08-01',
          currentVersionNumber: 1,
          status: 'Published',
          entries: [
            {
              id: 'ent-1',
              timetableScheduleId: 'sched-1',
              versionNumber: 1,
              dayOfWeek: 'Monday',
              startTime: '09:00',
              endTime: '11:00',
              durationHours: 2,
              slotKind: 'Lab',
              subjectName: 'Operating Systems Lab',
              facultyName: 'Dr. Dijkstra',
              roomLabel: 'LAB-201',
              isLabSession: true
            }
          ],
          versions: [],
          changeLogs: [],
          substitutions: []
        })
      ),
      getFacultyAvailability: vi.fn().mockReturnValue(of([])),
      getRoomAvailability: vi.fn().mockReturnValue(of([]))
    };

    const emptyPage = of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 });
    const mockAdminApi = {
      getAcademicYears: vi.fn().mockReturnValue(emptyPage),
      getSemesters: vi.fn().mockReturnValue(emptyPage),
      getCourses: vi.fn().mockReturnValue(emptyPage),
      getBranches: vi.fn().mockReturnValue(emptyPage),
      getSections: vi.fn().mockReturnValue(emptyPage),
      getSubjects: vi.fn().mockReturnValue(emptyPage),
      getClassrooms: vi.fn().mockReturnValue(emptyPage)
    };

    const mockContext = {
      ensureInitialized: vi.fn().mockResolvedValue(undefined),
      selectedCollegeId: vi.fn().mockReturnValue('col-1'),
      selectedCollegeName: vi.fn().mockReturnValue('Alpha College'),
      isPlatformScope: vi.fn().mockReturnValue(false),
      colleges: vi.fn().mockReturnValue([]),
      selectCollege: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [TimetableBuilderPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: TimetableAttendanceApiService, useValue: mockTtApi },
        { provide: AdminApiService, useValue: mockAdminApi },
        { provide: FacultyApiService, useValue: { getFaculty: vi.fn().mockReturnValue(emptyPage) } },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TimetableBuilderPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders master timetable studio and weekly lab slot card', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Master Timetable Studio');
    expect(el.textContent).toContain('Operating Systems Lab');
    expect(el.textContent).toContain('LAB-201');
  });
});
