import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { of } from 'rxjs';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { TimetableAttendanceApiService } from '@core/timetable-attendance/timetable-attendance-api.service';
import { AttendanceAnalyticsPage } from './attendance-analytics.page';

describe('AttendanceAnalyticsPage', () => {
  let fixture: ComponentFixture<AttendanceAnalyticsPage>;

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
          collegeName: 'Alpha College',
          totalSessions: 14,
          approvedSessions: 13,
          pendingApprovalSessions: 1,
          totalAttendanceMarks: 420,
          overallAttendancePercentage: 88.6,
          absenceMarksCount: 38,
          lateMarksCount: 18,
          pendingCorrectionsCount: 2,
          activeShortageAlertsCount: 1,
          parentNotificationsSentCount: 19,
          calendarDays: [
            {
              date: new Date().toISOString().slice(0, 10),
              sessionsCount: 3,
              presentCount: 82,
              lateCount: 3,
              absentCount: 5,
              excusedCount: 0,
              attendancePercentage: 94.4
            }
          ],
          bySubject: [
            {
              subjectId: 'sub-1',
              subjectCode: 'CS301',
              subjectName: 'Operating Systems',
              sessionsCount: 8,
              presentOrExcusedCount: 210,
              lateCount: 8,
              absentCount: 22,
              attendancePercentage: 90.8
            }
          ],
          shortageAlerts: [
            {
              id: 'alt-1',
              studentId: 'stu-1',
              studentIdNumber: 'STU-2026-00001',
              studentName: 'Aarav Mehta',
              email: 'aarav@alpha.edu',
              subjectName: 'Operating Systems',
              currentPercentage: 68.5,
              requiredPercentage: 75,
              severity: 'Critical',
              message: 'Aarav Mehta attendance in Operating Systems is 68.5%.',
              isAcknowledged: false,
              parentNotified: true,
              generatedAtUtc: new Date().toISOString()
            }
          ]
        })
      )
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
      imports: [AttendanceAnalyticsPage],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        MessageService,
        ConfirmationService,
        { provide: TimetableAttendanceApiService, useValue: mockApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(AttendanceAnalyticsPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders attendance analytics KPIs, calendar, and shortage alerts', () => {
    const el: HTMLElement = fixture.nativeElement;
    expect(el.textContent).toContain('Attendance Analytics & Reports');
    expect(el.textContent).toContain('88.6%');
    expect(el.textContent).toContain('Aarav Mehta');
  });
});
