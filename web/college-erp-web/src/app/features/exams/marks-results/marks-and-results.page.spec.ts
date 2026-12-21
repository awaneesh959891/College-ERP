import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { MarksAndResultsPage } from './marks-and-results.page';

describe('MarksAndResultsPage', () => {
  let fixture: ComponentFixture<MarksAndResultsPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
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
              status: 'MarksEntry',
              currentResultVersion: 0,
              slotCount: 1,
              hallTicketsCount: 2
            }
          ],
          totalCount: 1,
          pageNumber: 1,
          pageSize: 50,
          totalPages: 1
        })
      ),
      getExamCycleDetail: vi.fn().mockReturnValue(
        of({
          cycle: { id: 'cyc-1', name: 'Fall 2026 End-Semester' },
          slots: [
            {
              id: 'slot-1',
              examCycleId: 'cyc-1',
              subjectId: 'sub-1',
              subjectCode: 'CS401',
              subjectName: 'Compiler Design',
              isPracticalExam: false,
              examDate: '2026-12-08',
              startTime: '09:30',
              endTime: '12:30',
              internalMaxMarks: 30,
              externalMaxMarks: 70,
              practicalMaxMarks: 0,
              totalMaxMarks: 100,
              passingMarks: 40
            }
          ],
          hallAllocations: [],
          seatAssignments: [],
          hallTickets: []
        })
      ),
      getMarksGrid: vi.fn().mockReturnValue(
        of([
          {
            markId: 'mk-1',
            studentId: 'stu-1',
            studentIdNumber: 'STU-2026-00001',
            studentName: 'Nora Lin',
            internalMarks: 26,
            practicalMarks: 0,
            externalMarks: 58,
            graceMarks: 0,
            totalMarks: 84,
            maxMarks: 100,
            percentage: 84,
            letterGrade: 'A+',
            gradePoints: 9,
            isAbsent: false,
            outcome: 'Pass',
            status: 'Published',
            isLocked: true,
            resultVersionNumber: 1
          }
        ])
      ),
      getCycleResults: vi.fn().mockReturnValue(of([])),
      getResultVersions: vi.fn().mockReturnValue(of([])),
      getResultAuditLogs: vi.fn().mockReturnValue(of([])),
      getRevaluations: vi.fn().mockReturnValue(of([])),
      getBacklogs: vi.fn().mockReturnValue(of([]))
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
      imports: [MarksAndResultsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: ExamsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(MarksAndResultsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders marks entry grid and locked published mark badge', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Marks Entry, Results & Revaluations');
    expect(el.textContent).toContain('Nora Lin');
    expect(el.textContent).toContain('Published');
  });
});
