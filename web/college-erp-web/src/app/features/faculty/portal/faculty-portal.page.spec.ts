import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { FacultyPortalPage } from './faculty-portal.page';

describe('FacultyPortalPage', () => {
  let fixture: ComponentFixture<FacultyPortalPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockFacultyApi = {
      getFaculty: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 })),
      getPortalDashboard: vi.fn().mockReturnValue(
        of({
          hasLinkedFacultyProfile: true,
          overview: {
            facultyMemberId: 'fac-1',
            employeeCode: 'FAC-2026-0001',
            fullName: 'Dr. Alan Turing',
            email: 'alan@alpha.edu',
            phoneNumber: '555-3001',
            collegeName: 'Alpha University',
            primaryDepartmentName: 'Computer Science',
            designation: 'Professor',
            employmentType: 'FullTime',
            officeLocation: 'CS-401',
            status: 'Active',
            todaysClassesCount: 2,
            assignedSubjectsCount: 1,
            assignedClassesCount: 1,
            totalAssignedStudentsCount: 42,
            allocatedWeeklyHours: 12,
            maxWeeklyHours: 18,
            upcomingExamDutiesCount: 1,
            pendingLeaveRequestsCount: 0,
            activeSubstitutionsCount: 0,
            unreadAnnouncementsCount: 1
          },
          profile: null,
          todaysClasses: [],
          weeklyTimetable: [],
          assignedSubjects: [
            {
              id: 'sub-alloc-1',
              facultyMemberId: 'fac-1',
              facultyName: 'Dr. Alan Turing',
              academicYearId: 'ay-1',
              academicYearName: 'AY 2026-27',
              semesterId: 'sem-1',
              semesterName: 'Semester 1',
              courseId: 'crs-1',
              courseName: 'B.Tech CS',
              subjectId: 'sub-1',
              subjectCode: 'CS201',
              subjectName: 'Algorithms',
              sectionId: 'sec-1',
              sectionName: 'Section A',
              weeklyHours: 4,
              isPrimaryInstructor: true,
              isActive: true
            }
          ],
          assignedClasses: [],
          examResponsibilities: [],
          leaveRequests: [],
          substitutions: [],
          notifications: [],
          academicCalendar: []
        })
      ),
      getAttendanceSessions: vi.fn().mockReturnValue(of([])),
      getClassAssignments: vi.fn().mockReturnValue(of([])),
      getSubjectStudents: vi.fn().mockReturnValue(
        of([
          {
            studentId: 'stu-1',
            courseRegistrationId: 'reg-1',
            studentIdNumber: 'STU-2026-00001',
            rollNumber: 'CS-01',
            fullName: 'Liam Nguyen',
            email: 'liam@alpha.edu',
            courseName: 'B.Tech CS',
            sectionName: 'Section A',
            currentAttendancePercentage: 95,
            internalMarks: 38,
            externalMarks: 56,
            totalMarks: 94,
            letterGrade: 'A+',
            gradePoints: 9.6,
            registrationStatus: 'Completed'
          }
        ])
      )
    };

    const mockContext = {
      ensureInitialized: vi.fn().mockResolvedValue(undefined),
      selectedCollegeId: vi.fn().mockReturnValue('col-1'),
      selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
      isPlatformScope: vi.fn().mockReturnValue(false),
      colleges: vi.fn().mockReturnValue([]),
      selectCollege: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [FacultyPortalPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: FacultyApiService, useValue: mockFacultyApi },
        { provide: AdminCollegeContextService, useValue: mockContext },
        { provide: AuthService, useValue: { hasPermission: () => false } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(FacultyPortalPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders faculty portal overview and assigned subject student roster', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Faculty Portal Dashboard');
    expect(el.textContent).toContain('FAC-2026-0001');
    expect(el.textContent).toContain('42');
    expect(el.textContent).toContain('Algorithms');
  });
});
