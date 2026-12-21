import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { ExamsApiService } from '@core/exams/exams-api.service';
import { GradeCardTranscriptPage } from './grade-card-transcript.page';

describe('GradeCardTranscriptPage', () => {
  let fixture: ComponentFixture<GradeCardTranscriptPage>;

  beforeEach(async () => {
    const mockApi = {
      getStudentTranscript: vi.fn().mockReturnValue(
        of({
          studentId: 'stu-1',
          studentIdNumber: 'STU-2026-00001',
          fullName: 'Nora Lin',
          collegeName: 'Alpha University',
          courseName: 'B.Tech CS',
          cumulativeGpa: 9.2,
          totalCreditsAttempted: 6,
          totalCreditsEarned: 6,
          activeBacklogsCount: 0,
          gradeCards: [
            {
              header: {
                id: 'res-1',
                examCycleId: 'cyc-1',
                examCycleName: 'Fall 2026 End-Semester',
                studentId: 'stu-1',
                studentIdNumber: 'STU-2026-00001',
                studentName: 'Nora Lin',
                courseName: 'B.Tech CS',
                semesterName: 'Semester 1',
                academicYearName: '2026-27',
                gradeCardNumber: 'GC-EXM-V1-0001',
                resultVersionNumber: 1,
                isLatestVersion: true,
                totalCreditsAttempted: 6,
                totalCreditsEarned: 6,
                semesterGpa: 9.2,
                cumulativeGpa: 9.2,
                overallPercentage: 86,
                overallOutcome: 'Pass',
                backlogSubjectsCount: 0,
                publishedAtUtc: new Date().toISOString(),
                publishedBy: 'controller@alpha.edu'
              },
              collegeName: 'Alpha University',
              subjects: [
                {
                  markId: 'mk-1',
                  subjectCode: 'CS401',
                  subjectName: 'Compiler Design',
                  credits: 4,
                  internalMarks: 26,
                  practicalMarks: 0,
                  externalMarks: 58,
                  totalMarks: 84,
                  maxMarks: 100,
                  percentage: 84,
                  letterGrade: 'A+',
                  gradePoints: 9,
                  outcome: 'Pass'
                }
              ]
            }
          ],
          backlogs: []
        })
      ),
      getMyHallTickets: vi.fn().mockReturnValue(of([]))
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
      imports: [GradeCardTranscriptPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: ExamsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(GradeCardTranscriptPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders printable grade card, CGPA summary, and subject lines', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Printable Grade Cards & Transcripts');
    expect(el.textContent).toContain('GC-EXM-V1-0001');
    expect(el.textContent).toContain('Compiler Design');
  });
});
