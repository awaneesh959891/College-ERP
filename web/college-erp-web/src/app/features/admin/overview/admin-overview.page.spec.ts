import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AdminApiService } from '@core/admin/admin-api.service';
import { AdminCollegeContextService } from '@core/admin/admin-college-context.service';
import { AdminOverviewPage } from './admin-overview.page';

describe('AdminOverviewPage', () => {
  const mockAdminApi = {
    getOverview: () =>
      of({
        collegeId: 'col-1',
        collegeName: 'Northbridge Institute',
        campusCount: 2,
        departmentCount: 4,
        programCount: 3,
        courseCount: 5,
        branchCount: 6,
        subjectCount: 22,
        sectionCount: 8,
        buildingCount: 3,
        classroomCount: 18,
        holidayCount: 10,
        calendarEventCount: 6,
        publishedNoticeCount: 2,
        documentTemplateCount: 4,
        activeWorkflowCount: 2,
        configuredWorkingDaysCount: 6,
        currentAcademicYearName: '2026-27',
        currentSemesterName: 'Fall 2026'
      }),
    getNotices: () =>
      of({
        items: [],
        totalCount: 0,
        pageNumber: 1,
        pageSize: 4,
        totalPages: 0,
        hasPreviousPage: false,
        hasNextPage: false
      }),
    getCalendarEvents: () =>
      of({
        items: [],
        totalCount: 0,
        pageNumber: 1,
        pageSize: 4,
        totalPages: 0,
        hasPreviousPage: false,
        hasNextPage: false
      })
  };

  const mockContext = {
    colleges: signal([]),
    loading: signal(false),
    isPlatformScope: signal(false),
    selectedCollegeId: signal('col-1'),
    selectedCollegeName: signal('Northbridge Institute'),
    ensureInitialized: () => Promise.resolve(),
    selectCollege: () => undefined
  };

  it('should render overview KPI cards and module links after loading', async () => {
    await TestBed.configureTestingModule({
      imports: [AdminOverviewPage],
      providers: [
        provideRouter([]),
        { provide: AdminApiService, useValue: mockAdminApi },
        { provide: AdminCollegeContextService, useValue: mockContext }
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(AdminOverviewPage);
    fixture.detectChanges();
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const html = fixture.nativeElement as HTMLElement;
    expect(html.textContent).toContain('College Administration Control Center');
    expect(html.textContent).toContain('Northbridge Institute');
    expect(html.textContent).toContain('4 / 3');
    expect(html.textContent).toContain('Fall 2026');
  });
});
