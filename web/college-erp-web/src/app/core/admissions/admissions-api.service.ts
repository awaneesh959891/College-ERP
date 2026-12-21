import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  AdmissionApplicationDetail,
  AdmissionApplicationFilter,
  AdmissionApplicationListItem,
  AdmissionCycle,
  AdmissionDocument,
  AdmissionDocumentStatus,
  AdmissionFormConfig,
  AdmissionFormFieldSpec,
  AdmissionOfferLetter,
  AdmissionPayment,
  AdmissionQuotaRule,
  AdmissionReport,
  AdmissionRequiredDocumentSpec,
  AdmissionStage,
  CounselingAppointment,
  CounselingSession,
  CounselingSessionStatus,
  EnrolledStudentRecord,
  EntranceExam,
  EntranceExamScore,
  EntranceExamStatus,
  MeritListEntry,
  PaymentPurpose,
  PublicCollegeAnnouncement,
  PublicCollegePortal,
  ReservationCategory,
  SeatAllocation,
  SeatAllocationRunSummary,
  SubmitPublicApplicationPayload,
  SubmitPublicApplicationResponse,
  UpsertAdmissionCyclePayload
} from './admissions.models';

@Injectable({ providedIn: 'root' })
export class AdmissionsApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  // Public Portal & Applicant Self-Service
  getPublicAnnouncements(): Observable<PublicCollegeAnnouncement[]> {
    return this.api.get<PublicCollegeAnnouncement[]>('/public/admissions/colleges');
  }

  getPublicPortal(slug: string): Observable<PublicCollegePortal> {
    return this.api.get<PublicCollegePortal>(`/public/admissions/colleges/${encodeURIComponent(slug)}`);
  }

  submitPublicApplication(
    slug: string,
    payload: SubmitPublicApplicationPayload
  ): Observable<SubmitPublicApplicationResponse> {
    return this.api.post<SubmitPublicApplicationResponse, SubmitPublicApplicationPayload>(
      `/public/admissions/colleges/${encodeURIComponent(slug)}/applications`,
      payload
    );
  }

  uploadPublicDocument(
    applicationId: string,
    trackingAccessCode: string,
    documentTypeCode: string,
    documentName: string,
    file: File
  ): Observable<AdmissionDocument> {
    const formData = new FormData();
    formData.append('trackingAccessCode', trackingAccessCode);
    formData.append('documentTypeCode', documentTypeCode);
    formData.append('documentName', documentName);
    formData.append('file', file, file.name);
    return this.http.post<AdmissionDocument>(
      `${this.baseUrl}/public/admissions/applications/${applicationId}/documents`,
      formData
    );
  }

  downloadPublicDocument(
    applicationId: string,
    documentId: string,
    trackingAccessCode: string
  ): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/public/admissions/applications/${applicationId}/documents/${documentId}/download`,
      {
        params: new HttpParams().set('trackingAccessCode', trackingAccessCode),
        responseType: 'blob'
      }
    );
  }

  recordPublicPayment(payload: {
    applicationNumber: string;
    trackingAccessCode: string;
    purpose: PaymentPurpose;
    paymentMethod: string;
    transactionReference: string;
    notes?: string | null;
  }): Observable<AdmissionPayment> {
    return this.api.post('/public/admissions/payments', payload);
  }

  trackApplication(applicationNumber: string, trackingAccessCode: string): Observable<AdmissionApplicationDetail> {
    return this.api.post('/public/admissions/track', { applicationNumber, trackingAccessCode });
  }

  respondToOffer(
    applicationNumber: string,
    trackingAccessCode: string,
    accept: boolean
  ): Observable<AdmissionOfferLetter> {
    return this.api.post('/public/admissions/offers/respond', {
      applicationNumber,
      trackingAccessCode,
      accept
    });
  }

  // Setup: Cycles, Forms, Quotas, Entrance Exams, Counseling
  getCycles(collegeId?: string | null): Observable<AdmissionCycle[]> {
    return this.api.get<AdmissionCycle[]>('/admissions/cycles', {
      params: collegeId ? { collegeId } : undefined
    });
  }

  createCycle(payload: UpsertAdmissionCyclePayload): Observable<AdmissionCycle> {
    return this.api.post('/admissions/cycles', payload);
  }

  updateCycle(id: string, payload: UpsertAdmissionCyclePayload): Observable<AdmissionCycle> {
    return this.api.put(`/admissions/cycles/${id}`, payload);
  }

  deleteCycle(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete(`/admissions/cycles/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  getFormConfigs(collegeId?: string | null, admissionCycleId?: string | null): Observable<AdmissionFormConfig[]> {
    return this.api.get<AdmissionFormConfig[]>('/admissions/form-configs', {
      params: {
        collegeId: collegeId ?? undefined,
        admissionCycleId: admissionCycleId ?? undefined
      }
    });
  }

  upsertFormConfig(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    name: string;
    fields: AdmissionFormFieldSpec[];
    requiredDocuments: AdmissionRequiredDocumentSpec[];
    instructions?: string | null;
    isActive: boolean;
  }): Observable<AdmissionFormConfig> {
    return this.api.put('/admissions/form-configs', payload);
  }

  getQuotaRules(collegeId?: string | null, admissionCycleId?: string | null): Observable<AdmissionQuotaRule[]> {
    return this.api.get<AdmissionQuotaRule[]>('/admissions/quota-rules', {
      params: {
        collegeId: collegeId ?? undefined,
        admissionCycleId: admissionCycleId ?? undefined
      }
    });
  }

  createQuotaRule(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    courseId: string;
    branchId?: string | null;
    category: ReservationCategory;
    totalSeats: number;
    reservedPercentage: number;
    minimumQualificationPercentage: number;
    minimumEntranceScore: number;
    maxAgeYears?: number | null;
    isActive: boolean;
  }): Observable<AdmissionQuotaRule> {
    return this.api.post('/admissions/quota-rules', payload);
  }

  deleteQuotaRule(id: string, collegeId?: string | null): Observable<void> {
    return this.api.delete(`/admissions/quota-rules/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  getEntranceExams(collegeId?: string | null, admissionCycleId?: string | null): Observable<EntranceExam[]> {
    return this.api.get<EntranceExam[]>('/admissions/entrance-exams', {
      params: {
        collegeId: collegeId ?? undefined,
        admissionCycleId: admissionCycleId ?? undefined
      }
    });
  }

  createEntranceExam(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    courseId?: string | null;
    code: string;
    title: string;
    examDate: string;
    startTime: string;
    durationMinutes: number;
    venue: string;
    maxMarks: number;
    passingMarks: number;
    weightagePercentage: number;
    status: EntranceExamStatus;
    instructions?: string | null;
  }): Observable<EntranceExam> {
    return this.api.post('/admissions/entrance-exams', payload);
  }

  getExamScores(examId: string, collegeId?: string | null): Observable<EntranceExamScore[]> {
    return this.api.get<EntranceExamScore[]>(`/admissions/entrance-exams/${examId}/scores`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  recordExamScore(
    examId: string,
    payload: {
      collegeId?: string | null;
      applicationId: string;
      hallTicketNumber: string;
      marksObtained: number;
      isPresent: boolean;
      remarks?: string | null;
    }
  ): Observable<EntranceExamScore> {
    return this.api.post(`/admissions/entrance-exams/${examId}/scores`, payload);
  }

  getCounselingSessions(collegeId?: string | null, admissionCycleId?: string | null): Observable<CounselingSession[]> {
    return this.api.get<CounselingSession[]>('/admissions/counseling-sessions', {
      params: {
        collegeId: collegeId ?? undefined,
        admissionCycleId: admissionCycleId ?? undefined
      }
    });
  }

  createCounselingSession(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    title: string;
    sessionDate: string;
    startTime: string;
    endTime: string;
    venueOrMeetingLink: string;
    counselorName: string;
    maxSlots: number;
    status: CounselingSessionStatus;
    notes?: string | null;
  }): Observable<CounselingSession> {
    return this.api.post('/admissions/counseling-sessions', payload);
  }

  getAppointments(sessionId: string, collegeId?: string | null): Observable<CounselingAppointment[]> {
    return this.api.get<CounselingAppointment[]>(`/admissions/counseling-sessions/${sessionId}/appointments`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  scheduleAppointment(
    sessionId: string,
    payload: { collegeId?: string | null; applicationId: string; counselorNotes?: string | null }
  ): Observable<CounselingAppointment> {
    return this.api.post(`/admissions/counseling-sessions/${sessionId}/appointments`, payload);
  }

  markCounselingAttendance(
    appointmentId: string,
    payload: { collegeId?: string | null; attended: boolean; counselorNotes?: string | null }
  ): Observable<CounselingAppointment> {
    return this.api.put(`/admissions/counseling-appointments/${appointmentId}/attendance`, payload);
  }

  // Review, Selection, Seat Allocation, Offer, Payment & Enrollment Workflow
  getApplications(filter: AdmissionApplicationFilter): Observable<PagedResponse<AdmissionApplicationListItem>> {
    return this.api.getPaged<AdmissionApplicationListItem>('/admissions/applications', filter, {
      params: {
        collegeId: filter.collegeId ?? undefined,
        admissionCycleId: filter.admissionCycleId ?? undefined,
        courseId: filter.courseId ?? undefined,
        stage: filter.stage ?? undefined,
        category: filter.category ?? undefined
      }
    });
  }

  getApplicationDetail(id: string, collegeId?: string | null): Observable<AdmissionApplicationDetail> {
    return this.api.get<AdmissionApplicationDetail>(`/admissions/applications/${id}`, {
      params: collegeId ? { collegeId } : undefined
    });
  }

  exportApplications(filter: AdmissionApplicationFilter): Observable<Blob> {
    let params = new HttpParams()
      .set('pageNumber', filter.pageNumber)
      .set('pageSize', filter.pageSize);
    if (filter.searchTerm?.trim()) params = params.set('searchTerm', filter.searchTerm.trim());
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.admissionCycleId) params = params.set('admissionCycleId', filter.admissionCycleId);
    if (filter.stage) params = params.set('stage', filter.stage);
    if (filter.category) params = params.set('category', filter.category);
    return this.http.get(`${this.baseUrl}/admissions/applications/export`, { params, responseType: 'blob' });
  }

  uploadAdminDocument(
    applicationId: string,
    documentTypeCode: string,
    documentName: string,
    file: File,
    collegeId?: string | null
  ): Observable<AdmissionDocument> {
    const formData = new FormData();
    formData.append('documentTypeCode', documentTypeCode);
    formData.append('documentName', documentName);
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.post<AdmissionDocument>(
      `${this.baseUrl}/admissions/applications/${applicationId}/documents`,
      formData,
      { params }
    );
  }

  verifyDocument(
    documentId: string,
    payload: { collegeId?: string | null; status: AdmissionDocumentStatus; remarks?: string | null }
  ): Observable<AdmissionDocument> {
    return this.api.put(`/admissions/documents/${documentId}/verify`, payload);
  }

  downloadDocument(documentId: string, collegeId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.get(`${this.baseUrl}/admissions/documents/${documentId}/download`, {
      params,
      responseType: 'blob'
    });
  }

  evaluateEligibility(
    applicationId: string,
    payload: { collegeId?: string | null; overrideEligible?: boolean | null; notes?: string | null }
  ): Observable<AdmissionApplicationDetail> {
    return this.api.post(`/admissions/applications/${applicationId}/evaluate-eligibility`, payload);
  }

  generateMeritList(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    courseId?: string | null;
    qualificationWeightPercent: number;
    entranceWeightPercent: number;
  }): Observable<MeritListEntry[]> {
    return this.api.post('/admissions/merit-list/generate', payload);
  }

  getMeritList(admissionCycleId: string, courseId?: string | null, collegeId?: string | null): Observable<MeritListEntry[]> {
    return this.api.get<MeritListEntry[]>('/admissions/merit-list', {
      params: {
        admissionCycleId,
        courseId: courseId ?? undefined,
        collegeId: collegeId ?? undefined
      }
    });
  }

  runSeatAllocation(payload: {
    collegeId?: string | null;
    admissionCycleId: string;
    courseId?: string | null;
    offerExpiryDays: number;
  }): Observable<SeatAllocationRunSummary> {
    return this.api.post('/admissions/seat-allocations/run', payload);
  }

  promoteWaitlisted(
    allocationId: string,
    payload: { collegeId?: string | null; offerExpiryDays: number; remarks?: string | null }
  ): Observable<SeatAllocation> {
    return this.api.post(`/admissions/seat-allocations/${allocationId}/promote`, payload);
  }

  advanceStage(
    applicationId: string,
    payload: { collegeId?: string | null; targetStage: AdmissionStage; remarks?: string | null }
  ): Observable<AdmissionApplicationDetail> {
    return this.api.post(`/admissions/applications/${applicationId}/advance-stage`, payload);
  }

  decideApplication(
    applicationId: string,
    payload: { collegeId?: string | null; approve: boolean; remarks?: string | null }
  ): Observable<AdmissionApplicationDetail> {
    return this.api.post(`/admissions/applications/${applicationId}/decide`, payload);
  }

  issueOfferLetter(
    applicationId: string,
    payload: { collegeId?: string | null; validDays: number; customTuitionSummary?: string | null }
  ): Observable<AdmissionOfferLetter> {
    return this.api.post(`/admissions/applications/${applicationId}/offer-letter`, payload);
  }

  recordAdminPayment(
    applicationId: string,
    payload: {
      collegeId?: string | null;
      purpose: PaymentPurpose;
      amount: number;
      paymentMethod: string;
      transactionReference: string;
      notes?: string | null;
    }
  ): Observable<AdmissionPayment> {
    return this.api.post(`/admissions/applications/${applicationId}/payments`, payload);
  }

  confirmEnrollment(
    applicationId: string,
    payload: { collegeId?: string | null; sectionId?: string | null; remarks?: string | null }
  ): Observable<EnrolledStudentRecord> {
    return this.api.post(`/admissions/applications/${applicationId}/enroll`, payload);
  }

  getReport(collegeId?: string | null, admissionCycleId?: string | null): Observable<AdmissionReport> {
    return this.api.get<AdmissionReport>('/admissions/reports', {
      params: {
        collegeId: collegeId ?? undefined,
        admissionCycleId: admissionCycleId ?? undefined
      }
    });
  }

  exportReport(collegeId?: string | null, admissionCycleId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (admissionCycleId) params = params.set('admissionCycleId', admissionCycleId);
    return this.http.get(`${this.baseUrl}/admissions/reports/export`, { params, responseType: 'blob' });
  }
}
