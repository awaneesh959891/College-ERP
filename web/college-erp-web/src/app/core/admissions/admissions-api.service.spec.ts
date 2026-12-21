import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AdmissionsApiService } from './admissions-api.service';

describe('AdmissionsApiService', () => {
  let service: AdmissionsApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AdmissionsApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should call GET /api/v1/public/admissions/colleges/{slug}', () => {
    service.getPublicPortal('mit-tech').subscribe((res) => {
      expect(res.slug).toBe('mit-tech');
      expect(res.name).toBe('MIT Tech');
    });

    const req = httpMock.expectOne('/api/v1/public/admissions/colleges/mit-tech');
    expect(req.request.method).toBe('GET');
    req.flush({
      collegeId: 'col-1',
      slug: 'mit-tech',
      name: 'MIT Tech',
      primaryColor: '#4f46e5',
      secondaryColor: '#0ea5e9',
      primaryEmail: 'admissions@mitt.edu',
      openCycles: [],
      courses: []
    });
  });

  it('should upload FormData to public document endpoint', () => {
    const file = new File(['pdf-bytes'], 'transcript.pdf', { type: 'application/pdf' });
    service.uploadPublicDocument('app-1', 'CODE1234', 'TRANSCRIPT', 'Transcript', file).subscribe((doc) => {
      expect(doc.fileName).toBe('transcript.pdf');
    });

    const req = httpMock.expectOne('/api/v1/public/admissions/applications/app-1/documents');
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush({
      id: 'doc-1',
      documentTypeCode: 'TRANSCRIPT',
      documentName: 'Transcript',
      fileName: 'transcript.pdf',
      contentType: 'application/pdf',
      sizeBytes: 9,
      status: 'Pending',
      createdAtUtc: '2026-12-17T00:00:00Z'
    });
  });

  it('should call POST /api/v1/admissions/applications/{id}/enroll', () => {
    service.confirmEnrollment('app-1', { sectionId: 'sec-1' }).subscribe((enrolled) => {
      expect(enrolled.studentIdNumber).toBe('MIT-2026-00001');
    });

    const req = httpMock.expectOne('/api/v1/admissions/applications/app-1/enroll');
    expect(req.request.method).toBe('POST');
    req.flush({
      id: 'enr-1',
      applicationId: 'app-1',
      studentIdNumber: 'MIT-2026-00001',
      fullName: 'Ada Lovelace',
      email: 'ada@example.edu',
      phoneNumber: '+1-555-0100',
      academicYearName: '2026-27',
      courseName: 'B.Tech CS',
      category: 'General',
      admissionDate: '2026-12-17',
      enrolledAtUtc: '2026-12-17T00:00:00Z'
    });
  });
});
