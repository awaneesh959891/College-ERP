import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { StudentsApiService } from '@core/students/students-api.service';
import { StudentDirectoryPage } from './student-directory.page';

describe('StudentDirectoryPage', () => {
  let fixture: ComponentFixture<StudentDirectoryPage>;

  beforeEach(async () => {
    const mockStudentsApi = {
      getAnalytics: vi.fn().mockReturnValue(
        of({
          collegeId: 'col-1',
          collegeName: 'Alpha University',
          totalStudents: 140,
          activeStudents: 128,
          suspendedStudents: 2,
          withdrawnOrTransferredStudents: 4,
          alumniStudents: 6,
          hostelResidents: 64,
          transportUsers: 52,
          openRequestsCount: 5,
          openDisciplinaryCount: 1,
          averageAttendancePercentage: 89.2,
          averageGpa: 8.6,
          byStatus: [{ status: 'Active', label: 'Active', count: 128 }],
          byCourse: [{ courseId: 'c1', courseName: 'B.Tech CS', count: 140 }],
          byYear: [{ yearOfStudy: 1, label: 'Year 1', count: 140 }]
        })
      ),
      getStudents: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'stu-1',
              tenantId: 'col-1',
              studentIdNumber: 'STU-2026-00001',
              fullName: 'Maya Patel',
              firstName: 'Maya',
              lastName: 'Patel',
              email: 'maya@alpha.edu',
              phoneNumber: '555-8801',
              courseId: 'c1',
              courseName: 'B.Tech CS',
              academicYearId: 'ay-1',
              academicYearName: '2026-27',
              currentYearOfStudy: 1,
              batchLabel: '2026-2030',
              cumulativeGpa: 8.9,
              attendancePercentage: 92,
              totalCreditsEarned: 24,
              status: 'Active',
              isHostelResident: true,
              usesTransport: false,
              admissionDate: '2026-08-01'
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 20,
          totalPages: 1
        })
      )
    };

    const emptyPage = of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 100, totalPages: 0 });
    const mockAdminApi = {
      getCourses: vi.fn().mockReturnValue(emptyPage),
      getBranches: vi.fn().mockReturnValue(emptyPage),
      getAcademicYears: vi.fn().mockReturnValue(emptyPage),
      getSemesters: vi.fn().mockReturnValue(emptyPage),
      getSections: vi.fn().mockReturnValue(emptyPage)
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
      imports: [StudentDirectoryPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: StudentsApiService, useValue: mockStudentsApi },
        { provide: AdminApiService, useValue: mockAdminApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(StudentDirectoryPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('should render analytics KPIs and enrolled students table', () => {
    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Student Directory & Lifecycle');
    expect(text).toContain('140');
    expect(text).toContain('Maya Patel');
    expect(text).toContain('STU-2026-00001');
  });
});
