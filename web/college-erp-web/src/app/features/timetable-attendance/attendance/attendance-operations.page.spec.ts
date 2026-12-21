import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import { AttendanceOperationsPage } from './attendance-operations.page';

describe('AttendanceOperationsPage', () => {
  let fixture: ComponentFixture<AttendanceOperationsPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const emptyPage = of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 });
    const mockApi = {
      getSessions: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'sess-1',
              academicYearId: 'ay-1',
              semesterId: 'sem-1',
              semesterName: 'Semester 1',
              courseId: 'crs-1',
              courseName: 'B.Tech CS',
              subjectId: 'sub-1',
              subjectCode: 'CS301',
              subjectName: 'Operating Systems',
              facultyMemberId: 'fac-1',
              facultyName: 'Dr. Dijkstra',
              sessionDate: '2026-09-10',
              startTime: '09:00',
              endTime: '10:00',
              topicCovered: 'Process Scheduling',
              captureMethod: 'Manual',
              approvalStatus: 'Approved',
              isQrActive: true,
              presentCount: 28,
              absentCount: 2,
              lateCount: 1,
              excusedCount: 0,
              attendanceRatePercentage: 93.5
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 50,
          totalPages: 1
        })
      ),
      getCorrections: vi.fn().mockReturnValue(of([])),
      getBiometricDevices: vi.fn().mockReturnValue(of([])),
      getBiometricLogs: vi.fn().mockReturnValue(of([])),
      getRules: vi.fn().mockReturnValue(of([]))
    };

    const mockAdminApi = {
      getAcademicYears: vi.fn().mockReturnValue(emptyPage),
      getSemesters: vi.fn().mockReturnValue(emptyPage),
      getCourses: vi.fn().mockReturnValue(emptyPage),
      getSubjects: vi.fn().mockReturnValue(emptyPage),
      getSections: vi.fn().mockReturnValue(emptyPage),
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
      imports: [AttendanceOperationsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: TimetableAttendanceApiService, useValue: mockApi },
        { provide: AdminApiService, useValue: mockAdminApi },
        { provide: FacultyApiService, useValue: { getFaculty: vi.fn().mockReturnValue(emptyPage) } },
        { provide: StudentsApiService, useValue: { getStudents: vi.fn().mockReturnValue(emptyPage) } },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(AttendanceOperationsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders attendance operations sessions and live QR badge', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Attendance Operations & Rules');
    expect(el.textContent).toContain('Operating Systems');
    expect(el.textContent).toContain('QR Live');
  });
});
