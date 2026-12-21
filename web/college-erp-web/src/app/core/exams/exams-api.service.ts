import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  ExamAnalytics,
  ExamCategory,
  ExamCycleDetail,
  ExamCycleListItem,
  ExamCycleStatus,
  ExamHallAllocation,
  ExamHallTicket,
  ExamResultAuditLog,
  ExamResultVersion,
  ExamScheduleSlot,
  ExamSeatAssignment,
  ExamTypeConfig,
  GradingSystem,
  MarksGridRow,
  PublicHallTicketVerificationDto,
  QuestionBankItem,
  QuestionDifficulty,
  QuestionPaper,
  QuestionType,
  RevaluationRequest,
  RevaluationStatus,
  StudentBacklog,
  StudentSemesterResult,
  StudentTranscript
} from './exams.models';

@Injectable({ providedIn: 'root' })
export class ExamsApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getGradingSystems(collegeId?: string | null): Observable<GradingSystem[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<GradingSystem[]>('/exams/grading-systems', { params });
  }

  upsertGradingSystem(payload: {
    collegeId?: string | null;
    id?: string | null;
    code: string;
    name: string;
    scaleMaxPoints: number;
    passingPercentage: number;
    passingGradePoints: number;
    isDefault: boolean;
    description?: string | null;
    bands: {
      letterGrade: string;
      minPercentage: number;
      maxPercentage: number;
      gradePoints: number;
      isPassingGrade: boolean;
      performanceLabel?: string | null;
      displayOrder: number;
    }[];
  }): Observable<GradingSystem> {
    return this.api.post<GradingSystem>('/exams/grading-systems', payload);
  }

  getExamTypes(collegeId?: string | null): Observable<ExamTypeConfig[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<ExamTypeConfig[]>('/exams/types', { params });
  }

  createExamType(payload: {
    collegeId?: string | null;
    code: string;
    name: string;
    category: ExamCategory;
    defaultWeightagePercentage: number;
    defaultInternalMaxMarks: number;
    defaultExternalMaxMarks: number;
    defaultPracticalMaxMarks: number;
    passingPercentage: number;
    requiresHallTicket: boolean;
    allowsRevaluation: boolean;
  }): Observable<ExamTypeConfig> {
    return this.api.post<ExamTypeConfig>('/exams/types', payload);
  }

  getExamCycles(filters: {
    collegeId?: string | null;
    status?: ExamCycleStatus | null;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<ExamCycleListItem>> {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => {
      if (v !== null && v !== undefined && v !== '') {
        params = params.set(k, String(v));
      }
    });
    return this.api.get<PagedResponse<ExamCycleListItem>>('/exams/cycles', { params });
  }

  getExamCycleDetail(examCycleId: string, collegeId?: string | null): Observable<ExamCycleDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<ExamCycleDetail>(`/exams/cycles/${examCycleId}`, { params });
  }

  createExamCycle(payload: {
    collegeId?: string | null;
    code?: string | null;
    name: string;
    academicYearId: string;
    semesterId: string;
    courseId: string;
    branchId?: string | null;
    examTypeConfigId: string;
    gradingSystemId: string;
    startDate: string;
    endDate: string;
    minimumAttendanceForHallTicket: number;
    revaluationDeadline?: string | null;
    notes?: string | null;
  }): Observable<ExamCycleDetail> {
    return this.api.post<ExamCycleDetail>('/exams/cycles', payload);
  }

  createSlot(
    examCycleId: string,
    payload: {
      collegeId?: string | null;
      subjectId: string;
      isPracticalExam: boolean;
      examDate: string;
      startTime: string;
      endTime: string;
      internalMaxMarks: number;
      externalMaxMarks: number;
      practicalMaxMarks: number;
      passingMarks: number;
      questionPaperId?: string | null;
      instructions?: string | null;
      syncToStudentPortal?: boolean;
    }
  ): Observable<ExamScheduleSlot> {
    return this.api.post<ExamScheduleSlot>(`/exams/cycles/${examCycleId}/slots`, payload);
  }

  allocateHall(
    examCycleId: string,
    payload: {
      collegeId?: string | null;
      examScheduleSlotId: string;
      classroomId: string;
      allocatedCapacity?: number | null;
      chiefInvigilatorFacultyId?: string | null;
      assistantInvigilatorFacultyId?: string | null;
      notes?: string | null;
    }
  ): Observable<ExamHallAllocation> {
    return this.api.post<ExamHallAllocation>(`/exams/cycles/${examCycleId}/halls`, payload);
  }

  generateSeating(
    examCycleId: string,
    payload: { collegeId?: string | null; examScheduleSlotId: string; seatsPerRow?: number }
  ): Observable<ExamSeatAssignment[]> {
    return this.api.post<ExamSeatAssignment[]>(`/exams/cycles/${examCycleId}/seating`, payload);
  }

  generateHallTickets(
    examCycleId: string,
    payload: { collegeId?: string | null; enforceAttendanceThreshold?: boolean }
  ): Observable<ExamHallTicket[]> {
    return this.api.post<ExamHallTicket[]>(`/exams/cycles/${examCycleId}/hall-tickets`, payload);
  }

  revokeHallTicket(
    examCycleId: string,
    ticketId: string,
    payload: { collegeId?: string | null; reason?: string | null }
  ): Observable<ExamHallTicket> {
    return this.api.post<ExamHallTicket>(`/exams/cycles/${examCycleId}/hall-tickets/${ticketId}/revoke`, payload);
  }

  reissueHallTicket(
    examCycleId: string,
    ticketId: string,
    payload: { collegeId?: string | null; enforceAttendanceThreshold?: boolean; reason?: string | null }
  ): Observable<ExamHallTicket> {
    return this.api.post<ExamHallTicket>(`/exams/cycles/${examCycleId}/hall-tickets/${ticketId}/reissue`, payload);
  }

  getMyHallTickets(collegeId?: string | null, studentId?: string | null): Observable<ExamHallTicket[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<ExamHallTicket[]>('/exams/my-hall-tickets', { params });
  }

  verifyHallTicketPublic(ticketNumber: string): Observable<PublicHallTicketVerificationDto> {
    return this.http.get<PublicHallTicketVerificationDto>(
      `${this.baseUrl}/exams/hall-tickets/verify/${encodeURIComponent(ticketNumber.trim())}`
    );
  }

  getQuestionBank(collegeId?: string | null, subjectId?: string | null): Observable<QuestionBankItem[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (subjectId) params = params.set('subjectId', subjectId);
    return this.api.get<QuestionBankItem[]>('/exams/question-bank', { params });
  }

  createQuestionBankItem(payload: {
    collegeId?: string | null;
    subjectId: string;
    unitOrTopic: string;
    questionText: string;
    questionType: QuestionType;
    difficulty: QuestionDifficulty;
    marks: number;
    bloomsLevel?: string | null;
    modelAnswer?: string | null;
    authoredByFacultyId?: string | null;
  }): Observable<QuestionBankItem> {
    return this.api.post<QuestionBankItem>('/exams/question-bank', payload);
  }

  getQuestionPapers(collegeId?: string | null, subjectId?: string | null): Observable<QuestionPaper[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (subjectId) params = params.set('subjectId', subjectId);
    return this.api.get<QuestionPaper[]>('/exams/question-papers', { params });
  }

  createQuestionPaper(payload: {
    collegeId?: string | null;
    examCycleId?: string | null;
    subjectId: string;
    paperCode: string;
    title: string;
    setLabel?: string | null;
    totalMarks: number;
    durationMinutes: number;
    instructions?: string | null;
    items: { questionBankItemId: string; sectionLabel: string; allocatedMarks: number; isCompulsory: boolean }[];
  }): Observable<QuestionPaper> {
    return this.api.post<QuestionPaper>('/exams/question-papers', payload);
  }

  advancePaperStatus(paperId: string, action: 'moderate' | 'approve' | 'lock', collegeId?: string | null): Observable<QuestionPaper> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.post<QuestionPaper>(`/exams/question-papers/${paperId}/${action}`, {}, { params });
  }

  // Marks & Results APIs
  getMarksGrid(examScheduleSlotId: string, collegeId?: string | null): Observable<MarksGridRow[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<MarksGridRow[]>(`/exam-results/slots/${examScheduleSlotId}/marks`, { params });
  }

  batchEnterMarks(payload: {
    collegeId?: string | null;
    examScheduleSlotId: string;
    submitForVerification: boolean;
    entries: {
      studentId: string;
      internalMarks: number;
      practicalMarks: number;
      externalMarks: number;
      graceMarks: number;
      isAbsent: boolean;
      remarks?: string | null;
    }[];
  }): Observable<MarksGridRow[]> {
    return this.api.post<MarksGridRow[]>('/exam-results/marks', payload);
  }

  verifyMarks(payload: { collegeId?: string | null; examScheduleSlotId: string; studentIds?: string[] | null }): Observable<MarksGridRow[]> {
    return this.api.post<MarksGridRow[]>('/exam-results/marks/verify', payload);
  }

  approveMarks(payload: { collegeId?: string | null; examScheduleSlotId: string; studentIds?: string[] | null }): Observable<MarksGridRow[]> {
    return this.api.post<MarksGridRow[]>('/exam-results/marks/approve', payload);
  }

  publishResults(examCycleId: string, payload: { collegeId?: string | null; triggerReason?: string | null }): Observable<ExamResultVersion> {
    return this.api.post<ExamResultVersion>(`/exam-results/cycles/${examCycleId}/publish`, payload);
  }

  getCycleResults(examCycleId: string, collegeId?: string | null): Observable<StudentSemesterResult[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentSemesterResult[]>(`/exam-results/cycles/${examCycleId}/results`, { params });
  }

  getResultVersions(examCycleId: string, collegeId?: string | null): Observable<ExamResultVersion[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<ExamResultVersion[]>(`/exam-results/cycles/${examCycleId}/versions`, { params });
  }

  getResultAuditLogs(examCycleId: string, collegeId?: string | null): Observable<ExamResultAuditLog[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<ExamResultAuditLog[]>(`/exam-results/cycles/${examCycleId}/audit-logs`, { params });
  }

  getRevaluations(collegeId?: string | null, examCycleId?: string | null): Observable<RevaluationRequest[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (examCycleId) params = params.set('examCycleId', examCycleId);
    return this.api.get<RevaluationRequest[]>('/exam-results/revaluations', { params });
  }

  submitRevaluation(payload: { collegeId?: string | null; studentExamMarkId: string; reason: string }): Observable<RevaluationRequest> {
    return this.api.post<RevaluationRequest>('/exam-results/revaluations', payload);
  }

  reviewRevaluation(
    revaluationId: string,
    payload: {
      collegeId?: string | null;
      outcomeStatus: RevaluationStatus;
      revisedInternalMarks?: number | null;
      revisedPracticalMarks?: number | null;
      revisedExternalMarks?: number | null;
      revisedGraceMarks?: number | null;
      reviewerNotes?: string | null;
    }
  ): Observable<RevaluationRequest> {
    return this.api.post<RevaluationRequest>(`/exam-results/revaluations/${revaluationId}/review`, payload);
  }

  getBacklogs(collegeId?: string | null, studentId?: string | null): Observable<StudentBacklog[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<StudentBacklog[]>('/exam-results/backlogs', { params });
  }

  registerSupplementary(backlogId: string, payload: { collegeId?: string | null; supplementaryExamCycleId: string }): Observable<StudentBacklog> {
    return this.api.post<StudentBacklog>(`/exam-results/backlogs/${backlogId}/supplementary`, payload);
  }

  getStudentTranscript(collegeId?: string | null, studentId?: string | null): Observable<StudentTranscript> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<StudentTranscript>('/exam-results/transcript', { params });
  }

  getAnalytics(collegeId?: string | null, examCycleId?: string | null): Observable<ExamAnalytics> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (examCycleId) params = params.set('examCycleId', examCycleId);
    return this.api.get<ExamAnalytics>('/exam-results/analytics', { params });
  }

  exportAnalytics(collegeId?: string | null, examCycleId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (examCycleId) params = params.set('examCycleId', examCycleId);
    return this.http.get(`${this.baseUrl}/exam-results/analytics/export`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }
}
