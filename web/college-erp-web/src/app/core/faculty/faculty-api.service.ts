import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { BulkImportResult } from '@core/admin/admin.models';
import { PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  ClassAttendanceSession,
  EmploymentType,
  ExamDutyRole,
  FacultyAnnouncement,
  FacultyAttendanceRecord,
  FacultyAttendanceStatus,
  FacultyClassAllocation,
  FacultyDepartmentAssignment,
  FacultyDesignation,
  FacultyDetail,
  FacultyDocument,
  FacultyDocumentStatus,
  FacultyEmploymentHistory,
  FacultyExamResponsibility,
  FacultyLeaveRequest,
  FacultyLeaveType,
  FacultyListItem,
  FacultyPerformanceRecord,
  FacultyPortalDashboard,
  FacultyQualification,
  FacultyReport,
  FacultyStatus,
  FacultyStudentAssignment,
  FacultyStudentListItem,
  FacultySubjectAllocation,
  FacultySubstitution,
  FacultyTimetableSlot,
  FacultyWorkloadSummary,
  LeaveRequestStatus,
  PerformanceRecordType,
  PerformanceReviewStatus,
  StudentSessionAttendanceStatus,
  SubstitutionStatus
} from './faculty.models';

@Injectable({ providedIn: 'root' })
export class FacultyApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getFaculty(filter: {
    collegeId?: string | null;
    status?: FacultyStatus | null;
    departmentId?: string | null;
    designation?: FacultyDesignation | null;
    searchTerm?: string;
    sortBy?: string;
    sortDirection?: 'asc' | 'desc';
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<FacultyListItem>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.departmentId) params = params.set('departmentId', filter.departmentId);
    if (filter.designation) params = params.set('designation', filter.designation);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    if (filter.sortBy) params = params.set('sortBy', filter.sortBy);
    if (filter.sortDirection) params = params.set('sortDirection', filter.sortDirection);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<FacultyListItem>>('/faculty', { params });
  }

  getReport(collegeId?: string | null): Observable<FacultyReport> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyReport>('/faculty/reports', { params });
  }

  exportReport(collegeId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.get(`${this.baseUrl}/faculty/reports/export`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }

  exportFaculty(collegeId?: string | null, searchTerm?: string): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (searchTerm) params = params.set('searchTerm', searchTerm);
    return this.http.get(`${this.baseUrl}/faculty/export`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }

  bulkImportFaculty(collegeId: string | null | undefined, file: File): Observable<BulkImportResult> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.post<BulkImportResult>(`${this.baseUrl}/faculty/import`, formData, {
      params,
      withCredentials: true
    });
  }

  getFacultyDetail(facultyMemberId: string, collegeId?: string | null): Observable<FacultyDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyDetail>(`/faculty/${facultyMemberId}`, { params });
  }

  createFaculty(payload: {
    collegeId?: string | null;
    employeeCode?: string | null;
    firstName: string;
    middleName?: string | null;
    lastName: string;
    email: string;
    phoneNumber: string;
    dateOfBirth?: string | null;
    gender?: string | null;
    addressLine1: string;
    city: string;
    state: string;
    country: string;
    postalCode?: string | null;
    campusId?: string | null;
    primaryDepartmentId?: string | null;
    designation: FacultyDesignation;
    employmentType: EmploymentType;
    specialization?: string | null;
    joiningDate: string;
    probationEndDate?: string | null;
    maxWeeklyHours: number;
    officeLocation?: string | null;
    userId?: string | null;
    startActive: boolean;
  }): Observable<FacultyDetail> {
    return this.api.post<FacultyDetail, typeof payload>('/faculty', payload);
  }

  updateProfile(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      firstName: string;
      middleName?: string | null;
      lastName: string;
      phoneNumber: string;
      alternatePhone?: string | null;
      dateOfBirth?: string | null;
      gender: string;
      addressLine1: string;
      city: string;
      state: string;
      country: string;
      postalCode?: string | null;
      specialization?: string | null;
      officeLocation?: string | null;
      photoUrl?: string | null;
    }
  ): Observable<FacultyDetail> {
    return this.api.put<FacultyDetail, typeof payload>(
      `/faculty/${facultyMemberId}/profile`,
      payload
    );
  }

  completeOnboarding(facultyMemberId: string, collegeId?: string | null): Observable<FacultyDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.post<FacultyDetail, Record<string, never>>(
      `/faculty/${facultyMemberId}/complete-onboarding`,
      {},
      { params }
    );
  }

  updateStatus(
    facultyMemberId: string,
    payload: { collegeId?: string | null; status: FacultyStatus; reason?: string | null }
  ): Observable<FacultyDetail> {
    return this.api.put<FacultyDetail, typeof payload>(`/faculty/${facultyMemberId}/status`, payload);
  }

  linkUser(
    facultyMemberId: string,
    collegeId: string | null | undefined,
    userId: string | null
  ): Observable<FacultyDetail> {
    return this.api.put<FacultyDetail, { collegeId?: string | null; userId: string | null }>(
      `/faculty/${facultyMemberId}/link-user`,
      { collegeId, userId }
    );
  }

  upsertQualification(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      degreeName: string;
      fieldOfStudy: string;
      institution: string;
      universityOrBoard?: string | null;
      completionYear: number;
      gradeOrHonors?: string | null;
      isHighestQualification: boolean;
    }
  ): Observable<FacultyQualification> {
    return this.api.post<FacultyQualification, typeof payload>(
      `/faculty/${facultyMemberId}/qualifications`,
      payload
    );
  }

  deleteQualification(facultyMemberId: string, qualificationId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/${facultyMemberId}/qualifications/${qualificationId}`, { params });
  }

  upsertEmploymentHistory(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      organizationName: string;
      roleTitle: string;
      departmentName?: string | null;
      startDate: string;
      endDate?: string | null;
      isCurrent: boolean;
      responsibilities?: string | null;
    }
  ): Observable<FacultyEmploymentHistory> {
    return this.api.post<FacultyEmploymentHistory, typeof payload>(
      `/faculty/${facultyMemberId}/employment-history`,
      payload
    );
  }

  deleteEmploymentHistory(facultyMemberId: string, historyId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/${facultyMemberId}/employment-history/${historyId}`, { params });
  }

  addDepartmentAssignment(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      departmentId: string;
      roleTitle: string;
      isPrimary: boolean;
      effectiveFrom: string;
      effectiveTo?: string | null;
    }
  ): Observable<FacultyDepartmentAssignment> {
    return this.api.post<FacultyDepartmentAssignment, typeof payload>(
      `/faculty/${facultyMemberId}/department-assignments`,
      payload
    );
  }

  deleteDepartmentAssignment(facultyMemberId: string, assignmentId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/${facultyMemberId}/department-assignments/${assignmentId}`, { params });
  }

  uploadDocument(
    facultyMemberId: string,
    collegeId: string | null | undefined,
    documentCategory: string,
    documentName: string,
    file: File
  ): Observable<FacultyDocument> {
    const formData = new FormData();
    formData.append('documentCategory', documentCategory);
    formData.append('documentName', documentName);
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.post<FacultyDocument>(`${this.baseUrl}/faculty/${facultyMemberId}/documents`, formData, {
      params,
      withCredentials: true
    });
  }

  verifyDocument(
    documentId: string,
    collegeId: string | null | undefined,
    status: FacultyDocumentStatus,
    verificationNotes?: string | null
  ): Observable<FacultyDocument> {
    return this.api.put<
      FacultyDocument,
      { collegeId?: string | null; status: FacultyDocumentStatus; verificationNotes?: string | null }
    >(`/faculty/documents/${documentId}/verify`, { collegeId, status, verificationNotes });
  }

  downloadDocument(documentId: string, collegeId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.get(`${this.baseUrl}/faculty/documents/${documentId}/download`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }

  // Operations: Subject/Class Allocations, Timetable, Workload, Attendance, Leaves, Substitutions, Exams, Announcements, Performance
  getSubjectAllocations(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultySubjectAllocation[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultySubjectAllocation[]>('/faculty/subject-allocations', { params });
  }

  createSubjectAllocation(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      academicYearId: string;
      semesterId?: string | null;
      courseId: string;
      branchId?: string | null;
      subjectId: string;
      sectionId?: string | null;
      weeklyHours: number;
      isPrimaryInstructor: boolean;
    }
  ): Observable<FacultySubjectAllocation> {
    return this.api.post<FacultySubjectAllocation, typeof payload>(
      `/faculty/${facultyMemberId}/subject-allocations`,
      payload
    );
  }

  deleteSubjectAllocation(allocationId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/subject-allocations/${allocationId}`, { params });
  }

  getClassAllocations(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultyClassAllocation[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultyClassAllocation[]>('/faculty/class-allocations', { params });
  }

  createClassAllocation(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      academicYearId: string;
      semesterId?: string | null;
      sectionId: string;
      roleLabel: string;
      isClassAdvisor: boolean;
    }
  ): Observable<FacultyClassAllocation> {
    return this.api.post<FacultyClassAllocation, typeof payload>(
      `/faculty/${facultyMemberId}/class-allocations`,
      payload
    );
  }

  deleteClassAllocation(allocationId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/class-allocations/${allocationId}`, { params });
  }

  getTimetableSlots(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultyTimetableSlot[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultyTimetableSlot[]>('/faculty/timetable', { params });
  }

  createTimetableSlot(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      courseId: string;
      branchId?: string | null;
      sectionId?: string | null;
      semesterId?: string | null;
      subjectId?: string | null;
      subjectName: string;
      roomLabel?: string | null;
      dayOfWeek: number;
      startTime: string;
      endTime: string;
      sessionType: string;
    }
  ): Observable<FacultyTimetableSlot> {
    return this.api.post<FacultyTimetableSlot, typeof payload>(
      `/faculty/${facultyMemberId}/timetable`,
      payload
    );
  }

  deleteTimetableSlot(slotId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/faculty/timetable/${slotId}`, { params });
  }

  getWorkloadSummary(collegeId?: string | null): Observable<FacultyWorkloadSummary[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyWorkloadSummary[]>('/faculty/workload', { params });
  }

  getAttendance(filter: {
    collegeId?: string | null;
    facultyMemberId?: string | null;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<FacultyAttendanceRecord>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.facultyMemberId) params = params.set('facultyMemberId', filter.facultyMemberId);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 30);
    return this.api.get<PagedResponse<FacultyAttendanceRecord>>('/faculty/attendance', { params });
  }

  upsertAttendance(payload: {
    collegeId?: string | null;
    facultyMemberId: string;
    attendanceDate: string;
    status: FacultyAttendanceStatus;
    checkInTime?: string | null;
    checkOutTime?: string | null;
    hoursWorked: number;
    remarks?: string | null;
  }): Observable<FacultyAttendanceRecord> {
    return this.api.post<FacultyAttendanceRecord, typeof payload>('/faculty/attendance', payload);
  }

  getLeaveRequests(filter: {
    collegeId?: string | null;
    facultyMemberId?: string | null;
    status?: LeaveRequestStatus | null;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<FacultyLeaveRequest>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.facultyMemberId) params = params.set('facultyMemberId', filter.facultyMemberId);
    if (filter.status) params = params.set('status', filter.status);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<FacultyLeaveRequest>>('/faculty/leaves', { params });
  }

  reviewLeaveRequest(
    leaveRequestId: string,
    payload: { collegeId?: string | null; approve: boolean; comments?: string | null }
  ): Observable<FacultyLeaveRequest> {
    return this.api.post<FacultyLeaveRequest, typeof payload>(
      `/faculty/leaves/${leaveRequestId}/review`,
      payload
    );
  }

  getSubstitutions(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultySubstitution[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultySubstitution[]>('/faculty/substitutions', { params });
  }

  createSubstitution(payload: {
    collegeId?: string | null;
    originalFacultyId: string;
    substituteFacultyId: string;
    leaveRequestId?: string | null;
    subjectId?: string | null;
    sectionId?: string | null;
    subjectName: string;
    substitutionDate: string;
    startTime: string;
    endTime: string;
    roomLabel?: string | null;
    reason: string;
  }): Observable<FacultySubstitution> {
    return this.api.post<FacultySubstitution, typeof payload>('/faculty/substitutions', payload);
  }

  getExamResponsibilities(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultyExamResponsibility[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultyExamResponsibility[]>('/faculty/exam-responsibilities', { params });
  }

  createExamResponsibility(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      courseId?: string | null;
      semesterId?: string | null;
      subjectId?: string | null;
      examName: string;
      subjectName: string;
      dutyRole: ExamDutyRole;
      examDate: string;
      startTime: string;
      endTime: string;
      hallOrRoom?: string | null;
      notes?: string | null;
    }
  ): Observable<FacultyExamResponsibility> {
    return this.api.post<FacultyExamResponsibility, typeof payload>(
      `/faculty/${facultyMemberId}/exam-responsibilities`,
      payload
    );
  }

  getAnnouncements(collegeId?: string | null): Observable<FacultyAnnouncement[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyAnnouncement[]>('/faculty/announcements', { params });
  }

  createAnnouncement(payload: {
    collegeId?: string | null;
    departmentId?: string | null;
    targetFacultyMemberId?: string | null;
    title: string;
    messageBody: string;
    category: string;
    priority: string;
    isPinned: boolean;
  }): Observable<FacultyAnnouncement> {
    return this.api.post<FacultyAnnouncement, typeof payload>('/faculty/announcements', payload);
  }

  getPerformanceRecords(collegeId?: string | null, facultyMemberId?: string | null): Observable<FacultyPerformanceRecord[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultyPerformanceRecord[]>('/faculty/performance', { params });
  }

  createPerformanceRecord(
    facultyMemberId: string,
    payload: {
      collegeId?: string | null;
      academicYearId?: string | null;
      recordType: PerformanceRecordType;
      reviewPeriodLabel: string;
      title: string;
      summary: string;
      score?: number | null;
      maxScore?: number | null;
      ratingLabel?: string | null;
      status: PerformanceReviewStatus;
      recordedDate: string;
    }
  ): Observable<FacultyPerformanceRecord> {
    return this.api.post<FacultyPerformanceRecord, typeof payload>(
      `/faculty/${facultyMemberId}/performance`,
      payload
    );
  }

  // Faculty Portal Endpoints
  getPortalDashboard(facultyMemberId?: string | null, collegeId?: string | null): Observable<FacultyPortalDashboard> {
    let params = new HttpParams();
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyPortalDashboard>('/faculty-portal/dashboard', { params });
  }

  getSubjectStudents(
    subjectId: string,
    semesterId?: string | null,
    sectionId?: string | null,
    facultyMemberId?: string | null,
    collegeId?: string | null
  ): Observable<FacultyStudentListItem[]> {
    let params = new HttpParams();
    if (semesterId) params = params.set('semesterId', semesterId);
    if (sectionId) params = params.set('sectionId', sectionId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyStudentListItem[]>(`/faculty-portal/subjects/${subjectId}/students`, { params });
  }

  getAttendanceSessions(facultyMemberId?: string | null, collegeId?: string | null): Observable<ClassAttendanceSession[]> {
    let params = new HttpParams();
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<ClassAttendanceSession[]>('/faculty-portal/attendance-sessions', { params });
  }

  submitClassAttendance(
    payload: {
      collegeId?: string | null;
      academicYearId: string;
      semesterId: string;
      subjectId: string;
      sectionId?: string | null;
      sessionDate: string;
      startTime: string;
      endTime: string;
      topicCovered: string;
      entries: { studentId: string; status: StudentSessionAttendanceStatus; remarks?: string | null }[];
    },
    facultyMemberId?: string | null
  ): Observable<ClassAttendanceSession> {
    let params = new HttpParams();
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.post<ClassAttendanceSession, typeof payload>(
      '/faculty-portal/attendance-sessions',
      payload,
      { params }
    );
  }

  getClassAssignments(
    subjectId?: string | null,
    facultyMemberId?: string | null,
    collegeId?: string | null
  ): Observable<FacultyStudentAssignment[]> {
    let params = new HttpParams();
    if (subjectId) params = params.set('subjectId', subjectId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<FacultyStudentAssignment[]>('/faculty-portal/assignments', { params });
  }

  createClassAssignment(
    payload: {
      collegeId?: string | null;
      semesterId: string;
      subjectId: string;
      sectionId?: string | null;
      subjectName: string;
      title: string;
      description: string;
      dueAtUtc: string;
      maxScore: number;
    },
    facultyMemberId?: string | null
  ): Observable<FacultyStudentAssignment[]> {
    let params = new HttpParams();
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.post<FacultyStudentAssignment[], typeof payload>(
      '/faculty-portal/assignments',
      payload,
      { params }
    );
  }

  gradeAssignment(
    assignmentId: string,
    payload: { collegeId?: string | null; score: number; feedback?: string | null }
  ): Observable<FacultyStudentAssignment> {
    return this.api.put<FacultyStudentAssignment, typeof payload>(
      `/faculty-portal/assignments/${assignmentId}/grade`,
      payload
    );
  }

  batchEnterMarks(
    payload: {
      collegeId?: string | null;
      items: {
        courseRegistrationId: string;
        status: string;
        internalMarks?: number | null;
        externalMarks?: number | null;
        letterGrade?: string | null;
        gradePoints?: number | null;
      }[];
    },
    facultyMemberId?: string | null
  ): Observable<FacultyStudentListItem[]> {
    let params = new HttpParams();
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.post<FacultyStudentListItem[], typeof payload>(
      '/faculty-portal/marks-entry',
      payload,
      { params }
    );
  }

  submitSelfLeaveRequest(payload: {
    leaveType: FacultyLeaveType;
    startDate: string;
    endDate: string;
    reason: string;
  }): Observable<FacultyLeaveRequest> {
    return this.api.post<FacultyLeaveRequest, typeof payload>('/faculty-portal/leaves', payload);
  }

  cancelSelfLeaveRequest(leaveRequestId: string): Observable<FacultyLeaveRequest> {
    return this.api.post<FacultyLeaveRequest, Record<string, never>>(
      `/faculty-portal/leaves/${leaveRequestId}/cancel`,
      {}
    );
  }

  respondSelfSubstitution(
    substitutionId: string,
    payload: { status: SubstitutionStatus; notes?: string | null }
  ): Observable<FacultySubstitution> {
    return this.api.post<FacultySubstitution, typeof payload>(
      `/faculty-portal/substitutions/${substitutionId}/respond`,
      payload
    );
  }

  markAnnouncementRead(announcementId: string): Observable<void> {
    return this.api.post<void, Record<string, never>>(
      `/faculty-portal/announcements/${announcementId}/read`,
      {}
    );
  }

  updateSelfProfile(payload: {
    phoneNumber: string;
    alternatePhone?: string | null;
    addressLine1: string;
    city: string;
    state: string;
    country: string;
    postalCode?: string | null;
    officeLocation?: string | null;
    specialization?: string | null;
  }): Observable<FacultyDetail> {
    return this.api.put<FacultyDetail, typeof payload>('/faculty-portal/profile', payload);
  }
}
