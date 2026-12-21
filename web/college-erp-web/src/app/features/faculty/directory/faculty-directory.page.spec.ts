import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { FacultyApiService } from '@core/faculty/faculty-api.service';
import { FacultyDirectoryPage } from './faculty-directory.page';

describe('FacultyDirectoryPage', () => {
  let fixture: ComponentFixture<FacultyDirectoryPage>;

  beforeEach(async () => {
    const mockFacultyApi = {
      getReport: vi.fn().mockReturnValue(
        of({
          collegeId: 'col-1',
          collegeName: 'Alpha University',
          totalFaculty: 36,
          activeFaculty: 32,
          onboardingFaculty: 3,
          onLeaveOrSabbaticalFaculty: 1,
          averageWeeklyWorkloadHours: 14.5,
          AverageWorkloadUtilizationPercentage: 80.5,
          averageWorkloadUtilizationPercentage: 80.5,
          overloadedFacultyCount: 2,
          pendingLeaveRequestsCount: 4,
          activeSubstitutionsCount: 1,
          attendanceRatePercentage: 96.4,
          averagePerformanceScore: 91.2,
          byStatus: [{ status: 'Active', label: 'Active', count: 32 }],
          byDepartment: [{ departmentId: 'dept-1', departmentName: 'Computer Science', count: 14 }],
          workloadRows: []
        })
      ),
      getFaculty: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'fac-1',
              tenantId: 'col-1',
              employeeCode: 'FAC-2026-0001',
              fullName: 'Alan Turing',
              firstName: 'Alan',
              lastName: 'Turing',
              email: 'alan@alpha.edu',
              phoneNumber: '555-3001',
              primaryDepartmentId: 'dept-1',
              primaryDepartmentName: 'Computer Science',
              designation: 'Professor',
              employmentType: 'FullTime',
              specialization: 'Algorithms',
              joiningDate: '2026-07-15',
              maxWeeklyHours: 18,
              allocatedWeeklyHours: 14,
              assignedSubjectsCount: 3,
              assignedClassesCount: 1,
              status: 'Active',
              onboardingCompleted: true
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 20,
          totalPages: 1
        })
      )
    };

    const mockAdminApi = {
      getDepartments: vi.fn().mockReturnValue(of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 100, totalPages: 0 }))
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
      imports: [FacultyDirectoryPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: FacultyApiService, useValue: mockFacultyApi },
        { provide: AdminApiService, useValue: mockAdminApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(FacultyDirectoryPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders faculty directory metrics and faculty roster row', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Faculty Directory & Onboarding');
    expect(el.textContent).toContain('FAC-2026-0001');
    expect(el.textContent).toContain('Alan Turing');
  });
});
