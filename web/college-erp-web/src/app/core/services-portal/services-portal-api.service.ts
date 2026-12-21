import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  ApprovalStepDecision,
  GrievanceCategory,
  GrievancePriority,
  GrievanceStatus,
  HelpdeskTicketCategory,
  HelpdeskTicketDto,
  HelpdeskTicketStatus,
  LinkParentStudentRequest,
  ParentFacultyMessageDto,
  ParentMeetingRequestDto,
  ParentMeetingStatus,
  ParentPortalDashboardDto,
  ParentFeePaymentReceiptDto,
  ParentStudentLinkDto,
  PublicCertificateVerificationDto,
  ServiceApprovalAuditLogDto,
  ServiceApprovalChainDto,
  ServiceApprovalChainStepInput,
  ServiceRequestStatus,
  StudentGrievanceDto,
  StudentServiceRequestDto,
  StudentServicesSummaryDto,
  StudentServiceType,
  VerifiableCertificateDto
} from './services-portal.models';

@Injectable({ providedIn: 'root' })
export class ServicesPortalApiService {
  private readonly http = inject(HttpClient);
  private readonly parentBase = `${environment.apiBaseUrl}/parent-portal`;
  private readonly servicesBase = `${environment.apiBaseUrl}/student-services`;

  // Parent Portal
  getLinkedStudents(collegeId?: string | null): Observable<ParentStudentLinkDto[]> {
    const params = this.buildParams({ collegeId });
    return this.http.get<ParentStudentLinkDto[]>(`${this.parentBase}/linked-students`, { params });
  }

  linkParentStudent(payload: LinkParentStudentRequest): Observable<ParentStudentLinkDto> {
    return this.http.post<ParentStudentLinkDto>(`${this.parentBase}/links`, payload);
  }

  getParentDashboard(studentId?: string | null, collegeId?: string | null): Observable<ParentPortalDashboardDto> {
    const params = this.buildParams({ studentId, collegeId });
    return this.http.get<ParentPortalDashboardDto>(`${this.parentBase}/dashboard`, { params });
  }

  payParentFee(payload: {
    collegeId?: string | null;
    studentId: string;
    feeInvoiceId?: string | null;
    studentFeeItemId?: string | null;
    amount: number;
    paymentMethodSummary: string;
    idempotencyKey?: string | null;
    remarks?: string | null;
  }): Observable<ParentFeePaymentReceiptDto> {
    return this.http.post<ParentFeePaymentReceiptDto>(`${this.parentBase}/payments`, payload);
  }

  sendFacultyMessage(payload: {
    collegeId?: string | null;
    studentId: string;
    facultyId?: string | null;
    facultyName: string;
    subject: string;
    messageBody: string;
  }): Observable<ParentFacultyMessageDto> {
    return this.http.post<ParentFacultyMessageDto>(`${this.parentBase}/messages`, payload);
  }

  replyFacultyMessage(
    messageId: string,
    payload: { collegeId?: string | null; replyBody: string; markResolved: boolean }
  ): Observable<ParentFacultyMessageDto> {
    return this.http.post<ParentFacultyMessageDto>(`${this.parentBase}/messages/${messageId}/reply`, payload);
  }

  requestMeeting(payload: {
    collegeId?: string | null;
    studentId: string;
    facultyId?: string | null;
    facultyName: string;
    topic: string;
    notes?: string | null;
    preferredDateTimeUtc: string;
    meetingMode: string;
  }): Observable<ParentMeetingRequestDto> {
    return this.http.post<ParentMeetingRequestDto>(`${this.parentBase}/meetings`, payload);
  }

  respondMeeting(
    meetingId: string,
    payload: {
      collegeId?: string | null;
      status: ParentMeetingStatus;
      confirmedDateTimeUtc?: string | null;
      meetingLocationOrLink?: string | null;
      responseNotes?: string | null;
    }
  ): Observable<ParentMeetingRequestDto> {
    return this.http.post<ParentMeetingRequestDto>(`${this.parentBase}/meetings/${meetingId}/respond`, payload);
  }

  // Student Services
  getServicesSummary(collegeId?: string | null): Observable<StudentServicesSummaryDto> {
    const params = this.buildParams({ collegeId });
    return this.http.get<StudentServicesSummaryDto>(`${this.servicesBase}/summary`, { params });
  }

  getApprovalChains(collegeId?: string | null): Observable<ServiceApprovalChainDto[]> {
    const params = this.buildParams({ collegeId });
    return this.http.get<ServiceApprovalChainDto[]>(`${this.servicesBase}/approval-chains`, { params });
  }

  upsertApprovalChain(payload: {
    collegeId?: string | null;
    code: string;
    name: string;
    serviceType: StudentServiceType;
    description?: string | null;
    isDefault: boolean;
    isActive: boolean;
    steps: ServiceApprovalChainStepInput[];
  }): Observable<ServiceApprovalChainDto> {
    return this.http.post<ServiceApprovalChainDto>(`${this.servicesBase}/approval-chains`, payload);
  }

  getServiceRequests(
    collegeId?: string | null,
    studentId?: string | null,
    serviceType?: StudentServiceType | null,
    status?: ServiceRequestStatus | null
  ): Observable<StudentServiceRequestDto[]> {
    const params = this.buildParams({ collegeId, studentId, serviceType, status });
    return this.http.get<StudentServiceRequestDto[]>(`${this.servicesBase}/requests`, { params });
  }

  submitServiceRequest(payload: {
    collegeId?: string | null;
    studentId?: string | null;
    serviceType: StudentServiceType;
    approvalChainId?: string | null;
    purpose: string;
    additionalDetails?: string | null;
    targetInstitutionName?: string | null;
    documentReferenceName?: string | null;
    documentReferenceUrl?: string | null;
  }): Observable<StudentServiceRequestDto> {
    return this.http.post<StudentServiceRequestDto>(`${this.servicesBase}/requests`, payload);
  }

  decideApprovalStep(
    requestId: string,
    payload: {
      collegeId?: string | null;
      stepOrder: number;
      decision: ApprovalStepDecision;
      remarks?: string | null;
    }
  ): Observable<StudentServiceRequestDto> {
    return this.http.post<StudentServiceRequestDto>(`${this.servicesBase}/requests/${requestId}/decide`, payload);
  }

  verifyDocument(
    requestId: string,
    payload: { collegeId?: string | null; isVerified: boolean; verificationNotes?: string | null }
  ): Observable<StudentServiceRequestDto> {
    return this.http.post<StudentServiceRequestDto>(`${this.servicesBase}/requests/${requestId}/verify-document`, payload);
  }

  issueCertificate(
    requestId: string,
    payload: { collegeId?: string | null; summaryText?: string | null; expiresAtUtc?: string | null }
  ): Observable<VerifiableCertificateDto> {
    return this.http.post<VerifiableCertificateDto>(`${this.servicesBase}/requests/${requestId}/issue-certificate`, payload);
  }

  getCertificates(collegeId?: string | null, studentId?: string | null): Observable<VerifiableCertificateDto[]> {
    const params = this.buildParams({ collegeId, studentId });
    return this.http.get<VerifiableCertificateDto[]>(`${this.servicesBase}/certificates`, { params });
  }

  revokeCertificate(certificateId: string, payload: { collegeId?: string | null; reason: string }): Observable<VerifiableCertificateDto> {
    return this.http.post<VerifiableCertificateDto>(`${this.servicesBase}/certificates/${certificateId}/revoke`, payload);
  }

  verifyCertificateByCode(verificationCode: string): Observable<PublicCertificateVerificationDto> {
    return this.http.get<PublicCertificateVerificationDto>(`${this.servicesBase}/certificates/verify/${encodeURIComponent(verificationCode)}`);
  }

  getAuditLogs(collegeId?: string | null, serviceRequestId?: string | null): Observable<ServiceApprovalAuditLogDto[]> {
    const params = this.buildParams({ collegeId, serviceRequestId });
    return this.http.get<ServiceApprovalAuditLogDto[]>(`${this.servicesBase}/audit-logs`, { params });
  }

  getGrievances(collegeId?: string | null, studentId?: string | null): Observable<StudentGrievanceDto[]> {
    const params = this.buildParams({ collegeId, studentId });
    return this.http.get<StudentGrievanceDto[]>(`${this.servicesBase}/grievances`, { params });
  }

  submitGrievance(payload: {
    collegeId?: string | null;
    studentId?: string | null;
    isAnonymous: boolean;
    category: GrievanceCategory;
    priority: GrievancePriority;
    subject: string;
    description: string;
  }): Observable<StudentGrievanceDto> {
    return this.http.post<StudentGrievanceDto>(`${this.servicesBase}/grievances`, payload);
  }

  updateGrievance(
    grievanceId: string,
    payload: {
      collegeId?: string | null;
      status: GrievanceStatus;
      assignedToName?: string | null;
      escalate: boolean;
      resolutionNotes?: string | null;
    }
  ): Observable<StudentGrievanceDto> {
    return this.http.put<StudentGrievanceDto>(`${this.servicesBase}/grievances/${grievanceId}`, payload);
  }

  getTickets(collegeId?: string | null, studentId?: string | null): Observable<HelpdeskTicketDto[]> {
    const params = this.buildParams({ collegeId, studentId });
    return this.http.get<HelpdeskTicketDto[]>(`${this.servicesBase}/tickets`, { params });
  }

  createTicket(payload: {
    collegeId?: string | null;
    studentId?: string | null;
    category: HelpdeskTicketCategory;
    priority: GrievancePriority;
    subject: string;
    description: string;
  }): Observable<HelpdeskTicketDto> {
    return this.http.post<HelpdeskTicketDto>(`${this.servicesBase}/tickets`, payload);
  }

  addTicketComment(
    ticketId: string,
    payload: { collegeId?: string | null; body: string; isInternalNote: boolean }
  ): Observable<HelpdeskTicketDto> {
    return this.http.post<HelpdeskTicketDto>(`${this.servicesBase}/tickets/${ticketId}/comments`, payload);
  }

  updateTicketStatus(
    ticketId: string,
    payload: {
      collegeId?: string | null;
      status: HelpdeskTicketStatus;
      assignedToName?: string | null;
      resolutionSummary?: string | null;
    }
  ): Observable<HelpdeskTicketDto> {
    return this.http.put<HelpdeskTicketDto>(`${this.servicesBase}/tickets/${ticketId}`, payload);
  }

  private buildParams(entries: Record<string, string | null | undefined>): HttpParams {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(entries)) {
      if (v !== null && v !== undefined && v !== '') {
        params = params.set(k, v);
      }
    }
    return params;
  }
}
