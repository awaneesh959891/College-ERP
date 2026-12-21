import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import {
  AlumniPlacementRecordDto,
  CreateHrDesignationRequest,
  CreateHrExitRequest,
  CreateHrLeavePolicyRequest,
  CreateHrLeaveRequest,
  CreatePlacementCompanyRequest,
  CreatePlacementDriveRequest,
  CreatePlacementRecruiterRequest,
  CreateReimbursementClaimRequest,
  CreateSalaryStructureRequest,
  CreateStatutoryRuleRequest,
  DriveEligibilityCheckDto,
  HrAttendanceRecordDto,
  HrDepartmentSummaryDto,
  HrDesignationDto,
  HrEmployeeDocumentDto,
  HrEmployeeDto,
  HrExitRequestDto,
  HrLeavePolicyDto,
  HrLeaveRequestDto,
  HrPayrollConfigurationDto,
  HrPayrollRunDto,
  HrPayslipDto,
  HrReimbursementClaimDto,
  HrReportDto,
  InternshipStatus,
  InterviewMode,
  InterviewOutcome,
  OnboardEmployeeRequest,
  PlacementApplicationDto,
  PlacementApplicationStatus,
  PlacementCompanyDto,
  PlacementDriveDto,
  PlacementInterviewScheduleDto,
  PlacementOfferLetterDto,
  PlacementRecruiterDto,
  PlacementStatisticsDto,
  RecordHrAttendanceRequest,
  ReviewHrLeaveRequest,
  SalaryStructureDto,
  StatutoryRuleDto,
  StudentInternshipDto,
  StudentResumeDto,
  UpdateHrExitClearanceRequest,
  UpsertHrPayrollConfigurationRequest
} from './hr-placement.models';

@Injectable({ providedIn: 'root' })
export class HrPlacementApiService {
  private readonly http = inject(HttpClient);
  private readonly hrUrl = `${environment.apiBaseUrl}/hr`;
  private readonly placementUrl = `${environment.apiBaseUrl}/placement`;

  private params(collegeId?: string | null): HttpParams {
    let p = new HttpParams();
    if (collegeId) p = p.set('collegeId', collegeId);
    return p;
  }

  // ---- HR Core ----
  getDepartmentsSummary(collegeId?: string | null): Observable<HrDepartmentSummaryDto[]> {
    return this.http.get<HrDepartmentSummaryDto[]>(`${this.hrUrl}/departments`, { params: this.params(collegeId) });
  }

  getDesignations(collegeId?: string | null): Observable<HrDesignationDto[]> {
    return this.http.get<HrDesignationDto[]>(`${this.hrUrl}/designations`, { params: this.params(collegeId) });
  }

  createDesignation(payload: CreateHrDesignationRequest): Observable<HrDesignationDto> {
    return this.http.post<HrDesignationDto>(`${this.hrUrl}/designations`, payload);
  }

  getEmployees(collegeId?: string | null, search?: string): Observable<HrEmployeeDto[]> {
    let p = this.params(collegeId);
    if (search) p = p.set('search', search);
    return this.http.get<HrEmployeeDto[]>(`${this.hrUrl}/employees`, { params: p });
  }

  onboardEmployee(payload: OnboardEmployeeRequest): Observable<HrEmployeeDto> {
    return this.http.post<HrEmployeeDto>(`${this.hrUrl}/employees`, payload);
  }

  getLeavePolicies(collegeId?: string | null): Observable<HrLeavePolicyDto[]> {
    return this.http.get<HrLeavePolicyDto[]>(`${this.hrUrl}/leave-policies`, { params: this.params(collegeId) });
  }

  createLeavePolicy(payload: CreateHrLeavePolicyRequest): Observable<HrLeavePolicyDto> {
    return this.http.post<HrLeavePolicyDto>(`${this.hrUrl}/leave-policies`, payload);
  }

  getLeaveRequests(collegeId?: string | null): Observable<HrLeaveRequestDto[]> {
    return this.http.get<HrLeaveRequestDto[]>(`${this.hrUrl}/leave-requests`, { params: this.params(collegeId) });
  }

  createLeaveRequest(payload: CreateHrLeaveRequest): Observable<HrLeaveRequestDto> {
    return this.http.post<HrLeaveRequestDto>(`${this.hrUrl}/leave-requests`, payload);
  }

  reviewLeaveRequest(leaveRequestId: string, payload: ReviewHrLeaveRequest): Observable<HrLeaveRequestDto> {
    return this.http.post<HrLeaveRequestDto>(`${this.hrUrl}/leave-requests/${leaveRequestId}/review`, payload);
  }

  getAttendance(collegeId?: string | null, employeeId?: string | null): Observable<HrAttendanceRecordDto[]> {
    let p = this.params(collegeId);
    if (employeeId) p = p.set('employeeId', employeeId);
    return this.http.get<HrAttendanceRecordDto[]>(`${this.hrUrl}/attendance`, { params: p });
  }

  recordAttendance(payload: RecordHrAttendanceRequest): Observable<HrAttendanceRecordDto> {
    return this.http.post<HrAttendanceRecordDto>(`${this.hrUrl}/attendance`, payload);
  }

  getEmployeeDocuments(employeeId: string, collegeId?: string | null): Observable<HrEmployeeDocumentDto[]> {
    return this.http.get<HrEmployeeDocumentDto[]>(`${this.hrUrl}/employees/${employeeId}/documents`, {
      params: this.params(collegeId)
    });
  }

  uploadEmployeeDocument(
    employeeId: string,
    collegeId: string | null,
    documentType: string,
    title: string,
    file: File
  ): Observable<HrEmployeeDocumentDto> {
    const fd = new FormData();
    fd.append('documentType', documentType);
    fd.append('title', title);
    fd.append('file', file);
    return this.http.post<HrEmployeeDocumentDto>(`${this.hrUrl}/employees/${employeeId}/documents`, fd, {
      params: this.params(collegeId)
    });
  }

  downloadEmployeeDocument(documentId: string, collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.hrUrl}/documents/${documentId}/download`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }

  getExitRequests(collegeId?: string | null): Observable<HrExitRequestDto[]> {
    return this.http.get<HrExitRequestDto[]>(`${this.hrUrl}/exits`, { params: this.params(collegeId) });
  }

  createExitRequest(payload: CreateHrExitRequest): Observable<HrExitRequestDto> {
    return this.http.post<HrExitRequestDto>(`${this.hrUrl}/exits`, payload);
  }

  approveExitRequest(
    exitRequestId: string,
    approvedLastWorkingDate: string,
    collegeId?: string | null
  ): Observable<HrExitRequestDto> {
    return this.http.post<HrExitRequestDto>(`${this.hrUrl}/exits/${exitRequestId}/approve`, {
      collegeId,
      approvedLastWorkingDate
    });
  }

  updateExitClearance(exitRequestId: string, payload: UpdateHrExitClearanceRequest): Observable<HrExitRequestDto> {
    return this.http.post<HrExitRequestDto>(`${this.hrUrl}/exits/${exitRequestId}/clearances`, payload);
  }

  getHrReport(collegeId?: string | null): Observable<HrReportDto> {
    return this.http.get<HrReportDto>(`${this.hrUrl}/reports`, { params: this.params(collegeId) });
  }

  exportHrReport(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.hrUrl}/reports/export`, { params: this.params(collegeId), responseType: 'blob' });
  }

  // ---- Payroll & Statutory ----
  getPayrollConfig(collegeId?: string | null): Observable<HrPayrollConfigurationDto> {
    return this.http.get<HrPayrollConfigurationDto>(`${this.hrUrl}/payroll/configuration`, {
      params: this.params(collegeId)
    });
  }

  upsertPayrollConfig(payload: UpsertHrPayrollConfigurationRequest): Observable<HrPayrollConfigurationDto> {
    return this.http.put<HrPayrollConfigurationDto>(`${this.hrUrl}/payroll/configuration`, payload);
  }

  getStatutoryRules(collegeId?: string | null): Observable<StatutoryRuleDto[]> {
    return this.http.get<StatutoryRuleDto[]>(`${this.hrUrl}/payroll/statutory-rules`, {
      params: this.params(collegeId)
    });
  }

  createStatutoryRule(payload: CreateStatutoryRuleRequest): Observable<StatutoryRuleDto> {
    return this.http.post<StatutoryRuleDto>(`${this.hrUrl}/payroll/statutory-rules`, payload);
  }

  toggleStatutoryRule(ruleId: string, isActive: boolean, collegeId?: string | null): Observable<StatutoryRuleDto> {
    const p = this.params(collegeId).set('isActive', isActive);
    return this.http.post<StatutoryRuleDto>(`${this.hrUrl}/payroll/statutory-rules/${ruleId}/toggle`, {}, { params: p });
  }

  getSalaryStructures(collegeId?: string | null): Observable<SalaryStructureDto[]> {
    return this.http.get<SalaryStructureDto[]>(`${this.hrUrl}/payroll/salary-structures`, {
      params: this.params(collegeId)
    });
  }

  createSalaryStructure(payload: CreateSalaryStructureRequest): Observable<SalaryStructureDto> {
    return this.http.post<SalaryStructureDto>(`${this.hrUrl}/payroll/salary-structures`, payload);
  }

  getPayrollRuns(collegeId?: string | null): Observable<HrPayrollRunDto[]> {
    return this.http.get<HrPayrollRunDto[]>(`${this.hrUrl}/payroll/runs`, { params: this.params(collegeId) });
  }

  processPayrollRun(year: number, month: number, collegeId?: string | null): Observable<HrPayrollRunDto> {
    return this.http.post<HrPayrollRunDto>(`${this.hrUrl}/payroll/runs`, { collegeId, year, month });
  }

  approvePayrollRun(runId: string, collegeId?: string | null): Observable<HrPayrollRunDto> {
    return this.http.post<HrPayrollRunDto>(`${this.hrUrl}/payroll/runs/${runId}/approve`, {}, { params: this.params(collegeId) });
  }

  markPayrollRunPaid(runId: string, collegeId?: string | null): Observable<HrPayrollRunDto> {
    return this.http.post<HrPayrollRunDto>(`${this.hrUrl}/payroll/runs/${runId}/pay`, {}, { params: this.params(collegeId) });
  }

  getPayslips(collegeId?: string | null, payrollRunId?: string | null): Observable<HrPayslipDto[]> {
    let p = this.params(collegeId);
    if (payrollRunId) p = p.set('payrollRunId', payrollRunId);
    return this.http.get<HrPayslipDto[]>(`${this.hrUrl}/payroll/payslips`, { params: p });
  }

  getReimbursements(collegeId?: string | null): Observable<HrReimbursementClaimDto[]> {
    return this.http.get<HrReimbursementClaimDto[]>(`${this.hrUrl}/payroll/reimbursements`, {
      params: this.params(collegeId)
    });
  }

  createReimbursement(payload: CreateReimbursementClaimRequest): Observable<HrReimbursementClaimDto> {
    return this.http.post<HrReimbursementClaimDto>(`${this.hrUrl}/payroll/reimbursements`, payload);
  }

  reviewReimbursement(
    claimId: string,
    approve: boolean,
    notes?: string | null,
    collegeId?: string | null
  ): Observable<HrReimbursementClaimDto> {
    return this.http.post<HrReimbursementClaimDto>(`${this.hrUrl}/payroll/reimbursements/${claimId}/review`, {
      collegeId,
      approve,
      notes
    });
  }

  // ---- Placement ----
  getCompanies(collegeId?: string | null): Observable<PlacementCompanyDto[]> {
    return this.http.get<PlacementCompanyDto[]>(`${this.placementUrl}/companies`, { params: this.params(collegeId) });
  }

  createCompany(payload: CreatePlacementCompanyRequest): Observable<PlacementCompanyDto> {
    return this.http.post<PlacementCompanyDto>(`${this.placementUrl}/companies`, payload);
  }

  addRecruiter(companyId: string, payload: CreatePlacementRecruiterRequest): Observable<PlacementRecruiterDto> {
    return this.http.post<PlacementRecruiterDto>(`${this.placementUrl}/companies/${companyId}/recruiters`, payload);
  }

  getDrives(collegeId?: string | null): Observable<PlacementDriveDto[]> {
    return this.http.get<PlacementDriveDto[]>(`${this.placementUrl}/drives`, { params: this.params(collegeId) });
  }

  createDrive(payload: CreatePlacementDriveRequest): Observable<PlacementDriveDto> {
    return this.http.post<PlacementDriveDto>(`${this.placementUrl}/drives`, payload);
  }

  checkDriveEligibility(
    driveId: string,
    studentId?: string | null,
    collegeId?: string | null
  ): Observable<DriveEligibilityCheckDto> {
    let p = this.params(collegeId);
    if (studentId) p = p.set('studentId', studentId);
    return this.http.get<DriveEligibilityCheckDto>(`${this.placementUrl}/drives/${driveId}/eligibility`, { params: p });
  }

  getResumes(collegeId?: string | null, studentId?: string | null): Observable<StudentResumeDto[]> {
    let p = this.params(collegeId);
    if (studentId) p = p.set('studentId', studentId);
    return this.http.get<StudentResumeDto[]>(`${this.placementUrl}/resumes`, { params: p });
  }

  uploadResume(
    collegeId: string | null,
    studentId: string | null,
    title: string,
    skillsCsv: string | null,
    isDefault: boolean,
    file: File
  ): Observable<StudentResumeDto> {
    const fd = new FormData();
    if (studentId) fd.append('studentId', studentId);
    fd.append('title', title);
    if (skillsCsv) fd.append('skillsCsv', skillsCsv);
    fd.append('isDefault', String(isDefault));
    fd.append('file', file);
    return this.http.post<StudentResumeDto>(`${this.placementUrl}/resumes`, fd, { params: this.params(collegeId) });
  }

  downloadResume(resumeId: string, collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.placementUrl}/resumes/${resumeId}/download`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }

  getApplications(collegeId?: string | null, driveId?: string | null): Observable<PlacementApplicationDto[]> {
    let p = this.params(collegeId);
    if (driveId) p = p.set('driveId', driveId);
    return this.http.get<PlacementApplicationDto[]>(`${this.placementUrl}/applications`, { params: p });
  }

  submitApplication(
    placementDriveId: string,
    studentId: string | null,
    studentResumeId: string | null,
    collegeId?: string | null
  ): Observable<PlacementApplicationDto> {
    return this.http.post<PlacementApplicationDto>(`${this.placementUrl}/applications`, {
      collegeId,
      placementDriveId,
      studentId,
      studentResumeId
    });
  }

  advanceApplicationStage(
    applicationId: string,
    stageName: string,
    status: PlacementApplicationStatus,
    stageNotes?: string | null,
    collegeId?: string | null
  ): Observable<PlacementApplicationDto> {
    return this.http.post<PlacementApplicationDto>(`${this.placementUrl}/applications/${applicationId}/advance`, {
      collegeId,
      stageName,
      status,
      stageNotes
    });
  }

  getInterviews(collegeId?: string | null, driveId?: string | null): Observable<PlacementInterviewScheduleDto[]> {
    let p = this.params(collegeId);
    if (driveId) p = p.set('driveId', driveId);
    return this.http.get<PlacementInterviewScheduleDto[]>(`${this.placementUrl}/interviews`, { params: p });
  }

  scheduleInterview(payload: {
    collegeId?: string | null;
    placementDriveId: string;
    placementApplicationId: string;
    roundName: string;
    roundNumber: number;
    scheduledStartUtc: string;
    scheduledEndUtc: string;
    mode: InterviewMode;
    locationOrMeetingLink: string;
    panelMembers: string;
  }): Observable<PlacementInterviewScheduleDto> {
    return this.http.post<PlacementInterviewScheduleDto>(`${this.placementUrl}/interviews`, payload);
  }

  recordInterviewOutcome(
    interviewId: string,
    outcome: InterviewOutcome,
    feedbackScore?: number | null,
    feedbackNotes?: string | null,
    collegeId?: string | null
  ): Observable<PlacementInterviewScheduleDto> {
    return this.http.post<PlacementInterviewScheduleDto>(`${this.placementUrl}/interviews/${interviewId}/outcome`, {
      collegeId,
      outcome,
      feedbackScore,
      feedbackNotes
    });
  }

  getOfferLetters(collegeId?: string | null): Observable<PlacementOfferLetterDto[]> {
    return this.http.get<PlacementOfferLetterDto[]>(`${this.placementUrl}/offers`, { params: this.params(collegeId) });
  }

  issueOfferLetter(payload: {
    collegeId?: string | null;
    placementApplicationId: string;
    jobTitle: string;
    annualPackageCtc: number;
    currencyCode: string;
    joiningDate?: string | null;
    acceptanceDeadlineDate?: string | null;
    remarks?: string | null;
  }): Observable<PlacementOfferLetterDto> {
    return this.http.post<PlacementOfferLetterDto>(`${this.placementUrl}/offers`, payload);
  }

  respondOfferLetter(
    offerId: string,
    accept: boolean,
    remarks?: string | null,
    collegeId?: string | null
  ): Observable<PlacementOfferLetterDto> {
    return this.http.post<PlacementOfferLetterDto>(`${this.placementUrl}/offers/${offerId}/respond`, {
      collegeId,
      accept,
      remarks
    });
  }

  getInternships(collegeId?: string | null): Observable<StudentInternshipDto[]> {
    return this.http.get<StudentInternshipDto[]>(`${this.placementUrl}/internships`, {
      params: this.params(collegeId)
    });
  }

  createInternship(payload: {
    collegeId?: string | null;
    studentId: string;
    companyId?: string | null;
    companyName: string;
    roleTitle: string;
    startDate: string;
    endDate?: string | null;
    monthlyStipend: number;
    currencyCode: string;
    facultyMentorName?: string | null;
    industrySupervisorName?: string | null;
  }): Observable<StudentInternshipDto> {
    return this.http.post<StudentInternshipDto>(`${this.placementUrl}/internships`, payload);
  }

  updateInternshipStatus(
    internshipId: string,
    status: InternshipStatus,
    endDate?: string | null,
    evaluationRemarks?: string | null,
    collegeId?: string | null
  ): Observable<StudentInternshipDto> {
    return this.http.post<StudentInternshipDto>(`${this.placementUrl}/internships/${internshipId}/status`, {
      collegeId,
      status,
      endDate,
      evaluationRemarks
    });
  }

  getAlumniPlacements(collegeId?: string | null, graduationYear?: number | null): Observable<AlumniPlacementRecordDto[]> {
    let p = this.params(collegeId);
    if (graduationYear) p = p.set('graduationYear', graduationYear);
    return this.http.get<AlumniPlacementRecordDto[]>(`${this.placementUrl}/alumni`, { params: p });
  }

  createAlumniPlacement(payload: {
    collegeId?: string | null;
    studentId: string;
    graduationYear: number;
    companyName: string;
    jobTitle: string;
    location?: string | null;
    annualPackage?: number | null;
    currencyCode: string;
    employmentStartDate: string;
    isCurrentRole: boolean;
    isHigherStudies: boolean;
    institutionName?: string | null;
    linkedInUrl?: string | null;
  }): Observable<AlumniPlacementRecordDto> {
    return this.http.post<AlumniPlacementRecordDto>(`${this.placementUrl}/alumni`, payload);
  }

  getPlacementStatistics(collegeId?: string | null): Observable<PlacementStatisticsDto> {
    return this.http.get<PlacementStatisticsDto>(`${this.placementUrl}/statistics`, { params: this.params(collegeId) });
  }

  exportPlacementStatistics(collegeId?: string | null): Observable<Blob> {
    return this.http.get(`${this.placementUrl}/statistics/export`, {
      params: this.params(collegeId),
      responseType: 'blob'
    });
  }
}
