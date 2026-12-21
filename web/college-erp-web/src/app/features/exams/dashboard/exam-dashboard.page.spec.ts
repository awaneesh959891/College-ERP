import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { ExamDashboardPage } from './exam-dashboard.page';

describe('ExamDashboardPage', () => {
  let fixture: ComponentFixture<ExamDashboardPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
      getAnalytics: vi.fn().mockReturnValue(
        of({
          collegeId: 'col-1',
          collegeName: 'Alpha University',
          totalExamCycles: 3,
          publishedCyclesCount: 2,
          scheduledSlotsCount: 18,
          questionBankCount: 120,
          hallTicketsIssuedCount: 240,
          pendingRevaluationsCount: 4,
          openBacklogsCount: 6,
          overallPassPercentage: 92.4,
          averageCgpa: 8.75,
          gradeDistribution: [{ letterGrade: 'A+', count: 80 }],
          bySubject: [
            {
              subjectId: 'sub-1',
              subjectCode: 'CS401',
              subjectName: 'Compiler Design',
              totalAppeared: 120,
              passedCount: 112,
              failedCount: 6,
              absentCount: 2,
              passPercentage: 93.3,
              averagePercentage: 78.4
            }
          ]
        })
      ),
      getExamCycles: vi.fn().mockReturnValue(
        of({
          items: [
            {
              id: 'cyc-1',
              tenantId: 'col-1',
              code: 'EXM-2026-0001',
              name: 'Fall 2026 End-Semester',
              academicYearId: 'ay-1',
              academicYearName: '2026-27',
              semesterId: 'sem-1',
              semesterName: 'Semester 1',
              courseId: 'crs-1',
              courseName: 'B.Tech CS',
              examTypeConfigId: 'et-1',
              examTypeName: 'End Semester',
              examCategory: 'EndSemester',
              gradingSystemId: 'gs-1',
              gradingSystemName: 'CBCS-10',
              startDate: '2026-12-05',
              endDate: '2026-12-18',
              minimumAttendanceForHallTicket: 75,
              status: 'Published',
              currentResultVersion: 2,
              slotCount: 6,
              hallTicketsCount: 120
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 20,
          totalPages: 1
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
      imports: [ExamDashboardPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: ExamsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(ExamDashboardPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders exam control dashboard KPIs, charts, and cycle list', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Examination Control Dashboard');
    expect(el.textContent).toContain('92.4%');
    expect(el.textContent).toContain('Fall 2026 End-Semester');
  });
});
