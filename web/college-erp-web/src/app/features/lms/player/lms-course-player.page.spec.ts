import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { LmsApiService } from '@core/lms/lms-api.service';
import { LmsCoursePlayerPage } from './lms-course-player.page';

describe('LmsCoursePlayerPage', () => {
  let fixture: ComponentFixture<LmsCoursePlayerPage>;

  beforeEach(async () => {
    if (!globalThis.ResizeObserver) {
      globalThis.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      };
    }

    const mockApi = {
      getCourseDetail: vi.fn().mockReturnValue(
        of({
          course: {
            id: 'crs-1',
            code: 'CS501-LMS',
            title: 'Graph Algorithms Studio',
            instructorName: 'Dr. Dijkstra',
            status: 'Published',
            accessPolicy: 'EnrolledStudentsOnly',
            requireSequentialProgress: false,
            certificateEnabled: true,
            modulesCount: 1,
            lessonsCount: 1,
            enrolledCount: 20,
            isEnrolledByCurrentStudent: true,
            currentStudentCompletionPercent: 50
          },
          description: 'Master graph traversals and shortest paths.',
          minimumCompletionPercentForCertificate: 80,
          minimumPassScorePercent: 50,
          modules: [
            {
              id: 'mod-1',
              lmsCourseId: 'crs-1',
              title: 'Graph Traversal',
              sequenceOrder: 1,
              isPublished: true,
              isLockedForCurrentStudent: false,
              completedLessonsCount: 0,
              totalLessonsCount: 1,
              lessons: [
                {
                  id: 'les-1',
                  lmsLearningModuleId: 'mod-1',
                  title: 'Breadth First Search Lecture',
                  contentType: 'Mixed',
                  lectureNotesMarkdown: 'BFS uses a FIFO queue.',
                  attachmentFileName: 'bfs-notes.pdf',
                  durationMinutes: 25,
                  sequenceOrder: 1,
                  isPublished: true,
                  isPreviewAllowed: false,
                  isCompletedByCurrentStudent: false,
                  progressPercentByCurrentStudent: 0,
                  isLockedForCurrentStudent: false
                }
              ]
            }
          ],
          currentEnrollment: {
            id: 'enr-1',
            lmsCourseId: 'crs-1',
            studentId: 'stu-1',
            studentIdNumber: 'LMS-101',
            studentName: 'Alan Turing',
            accessRevoked: false,
            completionPercent: 50,
            completedLessonsCount: 1,
            averageAssignmentPercent: 90,
            averageQuizPercent: 85,
            enrolledAtUtc: '2026-12-01T10:00:00Z'
          }
        })
      ),
      getAssignments: vi.fn().mockReturnValue(of([])),
      getQuizzes: vi.fn().mockReturnValue(of([])),
      getDiscussions: vi.fn().mockReturnValue(of([])),
      getAnnouncements: vi.fn().mockReturnValue(of([])),
      getFacultyFeedback: vi.fn().mockReturnValue(of([]))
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

    const mockRoute = {
      snapshot: {
        paramMap: {
          get: () => 'crs-1'
        }
      }
    };

    await TestBed.configureTestingModule({
      imports: [LmsCoursePlayerPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        { provide: ActivatedRoute, useValue: mockRoute },
        { provide: LmsApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LmsCoursePlayerPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders lesson curriculum, notes viewer, and PDF attachment download button', () => {
    const html = fixture.nativeElement.textContent as string;
    expect(html).toContain('Graph Algorithms Studio');
    expect(html).toContain('Breadth First Search Lecture');
    expect(html).toContain('bfs-notes.pdf');
    expect(html).toContain('50%');
  });
});
