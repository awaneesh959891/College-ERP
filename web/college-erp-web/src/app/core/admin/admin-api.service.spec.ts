import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AdminApiService } from './admin-api.service';

describe('AdminApiService', () => {
  let service: AdminApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AdminApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should call GET /api/v1/admin/overview with optional collegeId', () => {
    service.getOverview('col-1').subscribe((res) => {
      expect(res.collegeId).toBe('col-1');
      expect(res.departmentCount).toBe(5);
    });

    const req = httpMock.expectOne(
      (r) => r.url === '/api/v1/admin/overview' && r.params.get('collegeId') === 'col-1'
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      collegeId: 'col-1',
      collegeName: 'MIT Tech',
      campusCount: 2,
      departmentCount: 5,
      programCount: 6,
      courseCount: 8,
      branchCount: 10,
      subjectCount: 40,
      sectionCount: 12,
      buildingCount: 3,
      classroomCount: 24,
      holidayCount: 14,
      calendarEventCount: 9,
      publishedNoticeCount: 4,
      documentTemplateCount: 3,
      activeWorkflowCount: 2,
      configuredWorkingDaysCount: 6
    });
  });

  it('should upload FormData when bulk importing departments CSV', () => {
    const file = new File(['Code,Name\nCSE,Computer Science'], 'departments.csv', { type: 'text/csv' });
    service.importDepartments(file, 'col-1').subscribe((res) => {
      expect(res.importedCount).toBe(1);
    });

    const req = httpMock.expectOne(
      (r) =>
        r.url === '/api/v1/admin/structure/departments/import' &&
        r.params.get('collegeId') === 'col-1'
    );
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush({ totalRows: 1, importedCount: 1, skippedCount: 0, errors: [] });
  });

  it('should request blob response when exporting departments workbook', () => {
    service.exportDepartments({ pageNumber: 1, pageSize: 10, searchTerm: 'CSE' }).subscribe((blob) => {
      expect(blob.size).toBeGreaterThan(0);
    });

    const req = httpMock.expectOne(
      (r) =>
        r.url === '/api/v1/admin/structure/departments/export' &&
        r.params.get('searchTerm') === 'CSE'
    );
    expect(req.request.method).toBe('GET');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['xlsx-bytes']));
  });
});
