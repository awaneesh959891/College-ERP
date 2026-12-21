import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentPortalPage } from './student-portal.page';

describe('StudentPortalPage', () => {
  let fixture: ComponentFixture<StudentPortalPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockStudentsApi = {
      getStudents: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50, totalPages: 0 })),
      getPortalDashboard: vi.fn().mockReturnValue(
        of({
          hasLinkedStudentProfile: true,
          overview: {
            studentId: 'stu-1',
            studentIdNumber: 'STU-2026-00001',
            fullName: 'Maya Patel',
            email: 'maya@alpha.edu',
            phoneNumber: '555-8801',
            collegeName: 'Alpha University',
            courseName: 'B.Tech CS',
            branchName: 'Data Science',
            academicYearName: 'AY 2026-27',
            semesterName: 'Semester 1',
            sectionName: 'A',
            currentYearOfStudy: 1,
            batchLabel: '2026-2030',
            status: 'Active',
            cumulativeGpa: 9.4,
            attendancePercentage: 91.5,
            totalCreditsEarned: 24,
            activeCoursesCount: 6,
            pendingAssignmentsCount: 2,
            upcomingExamsCount: 3,
            pendingFeeBalance: 450,
            feeCurrencyCode: 'USD',
            activeLibraryBooksCount: 1,
            unreadNotificationsCount: 2,
            openRequestsCount: 1
          },
          studentProfile: null,
          upcomingClasses: [],
          timetable: [],
          examSchedules: [],
          courseResults: [],
          semesterRegistrations: [],
          assignments: [],
          fees: { totalBilled: 1200, totalPaid: 750, totalDue: 450, currencyCode: 'USD', feeItems: [], payments: [] },
          notifications: [],
          announcements: [],
          documents: [],
          certificates: [],
          libraryLoans: [],
          hostel: { isHostelResident: true, blockName: 'North Hall', roomNumber: 'NH-204' },
          transport: { usesTransport: true, routeName: 'Route 4' },
          supportRequests: []
        })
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
      imports: [StudentPortalPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: StudentsApiService, useValue: mockStudentsApi },
        { provide: AdminCollegeContextService, useValue: mockContext },
        { provide: AuthService, useValue: { hasPermission: () => false } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(StudentPortalPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('should render student overview metrics and attendance percentage', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Maya Patel');
    expect(text).toContain('STU-2026-00001');
    expect(text).toContain('91.5%');
    expect(text).toContain('9.40');
  });
});
