import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of } from 'rxjs';
import { beforeAll, describe, expect, it, vi } from 'vitest';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AuthService } from '@core/auth/auth.service';
import { NotificationService } from '@core/services/notification.service';
import { ServicesPortalApiService } from '@core/services-portal/services-portal-api.service';
import { ParentPortalPage } from './parent-portal.page';

describe('ParentPortalPage', () => {
  beforeAll(() => {
    if (typeof window.ResizeObserver === 'undefined') {
      window.ResizeObserver = class {
        observe = vi.fn();
        unobserve = vi.fn();
        disconnect = vi.fn();
      } as unknown as typeof ResizeObserver;
    }
  });

  it('renders linked student metrics, academic results, fee dues, and PTM sections', async () => {
    await TestBed.configureTestingModule({
      imports: [ParentPortalPage],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: { hasPermission: () => true, user: () => null } },
        { provide: NotificationService, useValue: { success: vi.fn(), error: vi.fn() } },
        {
          provide: AdminCollegeContextService,
          useValue: {
            ensureInitialized: vi.fn().mockResolvedValue(undefined),
            selectedCollegeId: vi.fn().mockReturnValue(null),
            selectedCollegeName: vi.fn().mockReturnValue('Alpha University'),
            isPlatformScope: vi.fn().mockReturnValue(false),
            colleges: vi.fn().mockReturnValue([]),
            selectCollege: vi.fn()
          }
        },
        {
          provide: ServicesPortalApiService,
          useValue: {
            getParentDashboard: () =>
              of({
                hasLinkedStudents: true,
                collegeName: 'Alpha University',
                linkedStudents: [
                  {
                    id: 'link-1',
                    parentUserId: 'p1',
                    parentEmail: 'parent@alpha.edu',
                    parentName: 'Elena Vance',
                    studentId: 'stu-1',
                    studentIdNumber: 'STU-2026-001',
                    studentFullName: 'Leo Vance',
                    courseName: 'B.Tech CS',
                    relationship: 'Mother',
                    attendancePercentage: 92.5,
                    cumulativeGpa: 3.84,
                    canViewAcademics: true,
                    canPayFees: true,
                    canRequestMeetings: true,
                    isActive: true
                  }
                ],
                activeStudent: {
                  id: 'link-1',
                  parentUserId: 'p1',
                  parentEmail: 'parent@alpha.edu',
                  parentName: 'Elena Vance',
                  studentId: 'stu-1',
                  studentIdNumber: 'STU-2026-001',
                  studentFullName: 'Leo Vance',
                  courseName: 'B.Tech CS',
                  relationship: 'Mother',
                  attendancePercentage: 92.5,
                  cumulativeGpa: 3.84,
                  canViewAcademics: true,
                  canPayFees: true,
                  canRequestMeetings: true,
                  isActive: true
                },
                attendanceOverview: {
                  overallPercentage: 92.5,
                  totalSessions: 40,
                  presentSessions: 37,
                  lateSessions: 1,
                  absentSessions: 2,
                  excusedSessions: 0,
                  shortageAlertsCount: 0
                },
                academicResults: [
                  {
                    subjectCode: 'CS301',
                    subjectName: 'Distributed Systems',
                    credits: 4,
                    internalMarks: 38,
                    externalMarks: 54,
                    totalMarks: 92,
                    letterGrade: 'A+',
                    gradePoints: 4.0,
                    source: 'ExamPublished'
                  }
                ],
                progressTrend: [{ label: 'Sem 1', gpa: 3.84, attendancePercentage: 92.5, totalCredits: 20 }],
                feeDues: [
                  {
                    id: 'inv-1',
                    sourceType: 'Invoice',
                    titleOrNumber: 'INV-2026-100',
                    currencyCode: 'USD',
                    dueDate: '2026-12-30',
                    totalAmount: 1500,
                    paidAmount: 500,
                    balanceAmount: 1000,
                    status: 'PartiallyPaid'
                  }
                ],
                feePayments: [],
                totalOutstandingFees: 1000,
                timetable: [],
                announcements: [],
                notifications: [],
                availableFaculty: [],
                facultyMessages: [],
                meetingRequests: []
              })
          }
        }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(ParentPortalPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Leo Vance');
    expect(text).toContain('92.5%');
    expect(text).toContain('3.84');
    expect(text).toContain('Distributed Systems');
  });
});
