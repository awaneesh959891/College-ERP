import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { LmsApiService } from '@core/lms/lms-api.service';
import { LmsAnalyticsPage } from './lms-analytics.page';

describe('LmsAnalyticsPage', () => {
  let fixture: ComponentFixture<LmsAnalyticsPage>;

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
          totalCourses: 4,
          publishedCourses: 3,
          totalEnrollments: 120,
          averageCompletionPercent: 78.5,
          totalAssignments: 10,
          pendingGradingCount: 5,
          totalQuizAttempts: 88,
          quizPassRatePercent: 91.2,
          discussionThreadsCount: 24,
          certificatesIssuedCount: 42,
          byCourse: [
            {
              courseId: 'crs-1',
              courseCode: 'CS501-LMS',
              courseTitle: 'Graph Algorithms Studio',
              enrolledCount: 45,
              completedCount: 30,
              averageCompletionPercent: 82,
              averageAssessmentPercent: 89,
              certificatesIssuedCount: 30
            }
          ],
          topLearners: [
            {
              id: 'enr-1',
              lmsCourseId: 'crs-1',
              studentId: 'stu-1',
              studentIdNumber: 'LMS-101',
              studentName: 'Alan Turing',
              accessRevoked: false,
              completionPercent: 100,
              completedLessonsCount: 12,
              averageAssignmentPercent: 95,
              averageQuizPercent: 98,
              enrolledAtUtc: '2026-12-01T10:00:00Z'
            }
          ]
        })
      )
    };

    const mockContext = {
      ensureInitialized: vi.fn().mockResolvedValue(undefined),
      selectedCollegeId: vi.fn().mockReturnValue('col-1'),
      selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
      colleges: vi.fn().mockReturnValue([]),
      isPlatformScope: vi.fn().mockReturnValue(false),
      selectCollege: vi.fn(),
      loading: vi.fn().mockReturnValue(false)
    };

    await TestBed.configureTestingModule({
      imports: [LmsAnalyticsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: LmsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LmsAnalyticsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders LMS analytics KPIs, course charts, and top learner leaderboard', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('LMS Learning Analytics');
    expect(html).toContain('78.5%');
    expect(html).toContain('91.2%');
    expect(html).toContain('Alan Turing');
  });
});
