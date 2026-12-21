import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { BulkImportResult } from '@core/admin/admin.models';
import { PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  BatchPromoteResult,
  CertificateStatus,
  CertificateType,
  CommunicationChannel,
  DisciplinarySeverity,
  DisciplinaryStatus,
  GuardianRelationship,
  IdCardStatus,
  RegistrationStatus,
  StudentAcademicHistory,
  StudentAnalytics,
  StudentAssignment,
  StudentCertificate,
  StudentCommunication,
  StudentCourseRegistration,
  StudentDetail,
  StudentDisciplinaryRecord,
  StudentDocument,
  StudentDocumentStatus,
  StudentEmergencyContact,
  StudentExamSchedule,
  StudentFeeItem,
  StudentFeePayment,
  StudentFeeSummary,
  StudentFilter,
  StudentGender,
  StudentGuardian,
  StudentIdCard,
  StudentLibraryLoan,
  StudentLifecycleEvent,
  StudentListItem,
  StudentPortalDashboard,
  StudentRequestCategory,
  StudentRequestItem,
  StudentRequestPriority,
  StudentRequestStatus,
  StudentSemesterRegistration,
  StudentTimetableEntry
} from './students.models';

@Injectable({ providedIn: 'root' })
export class StudentsApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  // Directory & Profile Management
  getStudents(filter: StudentFilter): Observable<PagedResponse<StudentListItem>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.courseId) params = params.set('courseId', filter.courseId);
    if (filter.branchId) params = params.set('branchId', filter.branchId);
    if (filter.academicYearId) params = params.set('academicYearId', filter.academicYearId);
    if (filter.yearOfStudy) params = params.set('yearOfStudy', filter.yearOfStudy);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    if (filter.sortBy) params = params.set('sortBy', filter.sortBy);
    if (filter.sortDirection) params = params.set('sortDirection', filter.sortDirection);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<StudentListItem>>('/students', { params });
  }

  getAnalytics(collegeId?: string | null): Observable<StudentAnalytics> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentAnalytics>('/students/analytics', { params });
  }

  exportStudents(filter: StudentFilter): Observable<Blob> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    return this.http.get(`${this.baseUrl}/students/export`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }

  bulkImportStudents(collegeId: string | null | undefined, file: File): Observable<BulkImportResult> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.post<BulkImportResult>(`${this.baseUrl}/students/import`, formData, {
      params,
      withCredentials: true
    });
  }

  getStudentDetail(studentId: string, collegeId?: string | null): Observable<StudentDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentDetail>(`/students/${studentId}`, { params });
  }

  createStudent(payload: {
    collegeId?: string | null;
    studentIdNumber?: string | null;
    rollNumber?: string | null;
    firstName: string;
    middleName?: string | null;
    lastName: string;
    email: string;
    phoneNumber: string;
    dateOfBirth: string;
    gender: StudentGender;
    bloodGroup?: string | null;
    nationality?: string | null;
    reservationCategory?: string | null;
    addressLine1: string;
    addressLine2?: string | null;
    city: string;
    state: string;
    country: string;
    postalCode?: string | null;
    campusId?: string | null;
    departmentId?: string | null;
    academicProgramId?: string | null;
    courseId: string;
    branchId?: string | null;
    academicYearId: string;
    currentSemesterId?: string | null;
    sectionId?: string | null;
    currentYearOfStudy: number;
    batchLabel: string;
    admissionDate: string;
    expectedGraduationDate?: string | null;
    enrollmentType?: string | null;
    userId?: string | null;
  }): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>('/students', payload);
  }

  updatePersonalInfo(
    studentId: string,
    payload: {
      collegeId?: string | null;
      firstName: string;
      middleName?: string | null;
      lastName: string;
      phoneNumber: string;
      alternatePhone?: string | null;
      dateOfBirth: string;
      gender: StudentGender;
      bloodGroup?: string | null;
      nationality: string;
      reservationCategory?: string | null;
      addressLine1: string;
      addressLine2?: string | null;
      city: string;
      state: string;
      country: string;
      postalCode?: string | null;
      photoUrl?: string | null;
    }
  ): Observable<StudentDetail> {
    return this.api.put<StudentDetail, typeof payload>(`/students/${studentId}/personal`, payload);
  }

  updateEnrollment(
    studentId: string,
    payload: {
      collegeId?: string | null;
      rollNumber?: string | null;
      campusId?: string | null;
      departmentId?: string | null;
      academicProgramId?: string | null;
      courseId: string;
      branchId?: string | null;
      academicYearId: string;
      currentSemesterId?: string | null;
      sectionId?: string | null;
      currentYearOfStudy: number;
      batchLabel: string;
      expectedGraduationDate?: string | null;
      enrollmentType: string;
    }
  ): Observable<StudentDetail> {
    return this.api.put<StudentDetail, typeof payload>(`/students/${studentId}/enrollment`, payload);
  }

  updateCampusServices(
    studentId: string,
    payload: {
      collegeId?: string | null;
      isHostelResident: boolean;
      hostelBlockName?: string | null;
      hostelRoomNumber?: string | null;
      hostelBedNumber?: string | null;
      hostelWardenName?: string | null;
      hostelWardenPhone?: string | null;
      hostelFeeStatus?: string | null;
      usesTransport: boolean;
      transportRouteName?: string | null;
      transportBusNumber?: string | null;
      transportPickupStop?: string | null;
      transportPickupTime?: string | null;
      transportDriverName?: string | null;
      transportDriverPhone?: string | null;
      transportPassNumber?: string | null;
    }
  ): Observable<StudentDetail> {
    return this.api.put<StudentDetail, typeof payload>(
      `/students/${studentId}/campus-services`,
      payload
    );
  }

  linkUser(studentId: string, collegeId: string | null | undefined, userId: string | null): Observable<StudentDetail> {
    return this.api.put<StudentDetail, { collegeId?: string | null; userId: string | null }>(
      `/students/${studentId}/link-user`,
      { collegeId, userId }
    );
  }

  deleteStudent(studentId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/${studentId}`, { params });
  }

  upsertGuardian(
    studentId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      fullName: string;
      relationship: GuardianRelationship;
      phoneNumber: string;
      email?: string | null;
      occupation?: string | null;
      address?: string | null;
      isPrimaryGuardian: boolean;
      receivesPortalNotifications: boolean;
    }
  ): Observable<StudentGuardian> {
    return this.api.post<StudentGuardian, typeof payload>(`/students/${studentId}/guardians`, payload);
  }

  deleteGuardian(studentId: string, guardianId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/${studentId}/guardians/${guardianId}`, { params });
  }

  upsertEmergencyContact(
    studentId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      contactName: string;
      relationship: string;
      primaryPhone: string;
      secondaryPhone?: string | null;
      email?: string | null;
      address?: string | null;
      priorityOrder: number;
    }
  ): Observable<StudentEmergencyContact> {
    return this.api.post<StudentEmergencyContact, typeof payload>(
      `/students/${studentId}/emergency-contacts`,
      payload
    );
  }

  deleteEmergencyContact(studentId: string, contactId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/${studentId}/emergency-contacts/${contactId}`, { params });
  }

  upsertAcademicHistory(
    studentId: string,
    payload: {
      collegeId?: string | null;
      id?: string | null;
      qualificationLevel: string;
      institutionName: string;
      boardOrUniversity?: string | null;
      passingYear: number;
      percentageOrGpa?: number | null;
      gradeOrDivision?: string | null;
      rollOrRegistrationNumber?: string | null;
      remarks?: string | null;
    }
  ): Observable<StudentAcademicHistory> {
    return this.api.post<StudentAcademicHistory, typeof payload>(
      `/students/${studentId}/academic-history`,
      payload
    );
  }

  deleteAcademicHistory(studentId: string, historyId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/${studentId}/academic-history/${historyId}`, { params });
  }

  uploadDocument(
    studentId: string,
    collegeId: string | null | undefined,
    documentCategory: string,
    documentName: string,
    file: File
  ): Observable<StudentDocument> {
    const formData = new FormData();
    formData.append('documentCategory', documentCategory);
    formData.append('documentName', documentName);
    formData.append('file', file, file.name);
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.post<StudentDocument>(`${this.baseUrl}/students/${studentId}/documents`, formData, {
      params,
      withCredentials: true
    });
  }

  verifyDocument(
    documentId: string,
    collegeId: string | null | undefined,
    status: StudentDocumentStatus,
    verificationNotes?: string | null
  ): Observable<StudentDocument> {
    return this.api.put<
      StudentDocument,
      { collegeId?: string | null; status: StudentDocumentStatus; verificationNotes?: string | null }
    >(`/students/documents/${documentId}/verify`, { collegeId, status, verificationNotes });
  }

  downloadDocument(documentId: string, collegeId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.get(`${this.baseUrl}/students/documents/${documentId}/download`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }

  deleteDocument(documentId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/documents/${documentId}`, { params });
  }

  issueIdCard(
    studentId: string,
    collegeId: string | null | undefined,
    validUntil?: string | null,
    reason?: string | null
  ): Observable<StudentIdCard> {
    return this.api.post<
      StudentIdCard,
      { collegeId?: string | null; validUntil?: string | null; reason?: string | null }
    >(`/students/${studentId}/id-cards`, { collegeId, validUntil, reason });
  }

  updateIdCardStatus(
    cardId: string,
    collegeId: string | null | undefined,
    status: IdCardStatus,
    reason?: string | null
  ): Observable<StudentIdCard> {
    return this.api.put<
      StudentIdCard,
      { collegeId?: string | null; status: IdCardStatus; reason?: string | null }
    >(`/students/id-cards/${cardId}/status`, { collegeId, status, reason });
  }

  // Lifecycle & Registrations
  getSemesterRegistrations(
    studentId: string,
    collegeId?: string | null
  ): Observable<StudentSemesterRegistration[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentSemesterRegistration[]>(
      `/students/${studentId}/semester-registrations`,
      { params }
    );
  }

  registerSemester(
    studentId: string,
    payload: {
      collegeId?: string | null;
      academicYearId: string;
      semesterId: string;
      sectionId?: string | null;
      yearOfStudy: number;
      remarks?: string | null;
    }
  ): Observable<StudentSemesterRegistration> {
    return this.api.post<StudentSemesterRegistration, typeof payload>(
      `/students/${studentId}/semester-registrations`,
      payload
    );
  }

  updateSemesterRegistration(
    registrationId: string,
    payload: {
      collegeId?: string | null;
      status: RegistrationStatus;
      semesterGpa?: number | null;
      attendancePercentage?: number | null;
      remarks?: string | null;
    }
  ): Observable<StudentSemesterRegistration> {
    return this.api.put<StudentSemesterRegistration, typeof payload>(
      `/students/semester-registrations/${registrationId}`,
      payload
    );
  }

  getCourseRegistrations(
    studentId: string,
    collegeId?: string | null
  ): Observable<StudentCourseRegistration[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentCourseRegistration[]>(
      `/students/${studentId}/course-registrations`,
      { params }
    );
  }

  registerCourse(
    studentId: string,
    payload: {
      collegeId?: string | null;
      academicYearId: string;
      semesterId: string;
      subjectId: string;
      sectionId?: string | null;
      isRepeatAttempt: boolean;
    }
  ): Observable<StudentCourseRegistration> {
    return this.api.post<StudentCourseRegistration, typeof payload>(
      `/students/${studentId}/course-registrations`,
      payload
    );
  }

  updateCourseAcademics(
    courseRegistrationId: string,
    payload: {
      collegeId?: string | null;
      status: RegistrationStatus;
      attendancePercentage?: number | null;
      internalMarks?: number | null;
      externalMarks?: number | null;
      letterGrade?: string | null;
      gradePoints?: number | null;
    }
  ): Observable<StudentCourseRegistration> {
    return this.api.put<StudentCourseRegistration, typeof payload>(
      `/students/course-registrations/${courseRegistrationId}/academics`,
      payload
    );
  }

  dropCourse(courseRegistrationId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/students/course-registrations/${courseRegistrationId}`, { params });
  }

  getLifecycleEvents(studentId: string, collegeId?: string | null): Observable<StudentLifecycleEvent[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentLifecycleEvent[]>(`/students/${studentId}/lifecycle-events`, { params });
  }

  promoteStudent(
    studentId: string,
    payload: {
      collegeId?: string | null;
      targetAcademicYearId: string;
      targetSemesterId?: string | null;
      targetSectionId?: string | null;
      targetYearOfStudy: number;
      remarks?: string | null;
    }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(`/students/${studentId}/promote`, payload);
  }

  batchPromote(payload: {
    collegeId?: string | null;
    studentIds: string[];
    targetAcademicYearId: string;
    targetSemesterId?: string | null;
    targetSectionId?: string | null;
    targetYearOfStudy: number;
    remarks?: string | null;
  }): Observable<BatchPromoteResult> {
    return this.api.post<BatchPromoteResult, typeof payload>('/students/promote-batch', payload);
  }

  transferBranch(
    studentId: string,
    payload: {
      collegeId?: string | null;
      newDepartmentId: string;
      newCourseId: string;
      newBranchId?: string | null;
      newSectionId?: string | null;
      reason: string;
    }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(
      `/students/${studentId}/transfer-branch`,
      payload
    );
  }

  transferCollege(
    studentId: string,
    payload: {
      collegeId?: string | null;
      destinationCollegeName: string;
      transferDate: string;
      reason: string;
    }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(
      `/students/${studentId}/transfer-college`,
      payload
    );
  }

  suspendStudent(
    studentId: string,
    payload: { collegeId?: string | null; reason: string; suspendedUntilUtc?: string | null }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(`/students/${studentId}/suspend`, payload);
  }

  reinstateStudent(
    studentId: string,
    payload: { collegeId?: string | null; remarks: string }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(`/students/${studentId}/reinstate`, payload);
  }

  withdrawStudent(
    studentId: string,
    payload: { collegeId?: string | null; withdrawalDate: string; reason: string }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(`/students/${studentId}/withdraw`, payload);
  }

  convertToAlumni(
    studentId: string,
    payload: {
      collegeId?: string | null;
      graduationDate: string;
      alumniEmail?: string | null;
      currentEmployer?: string | null;
      remarks: string;
    }
  ): Observable<StudentDetail> {
    return this.api.post<StudentDetail, typeof payload>(
      `/students/${studentId}/convert-alumni`,
      payload
    );
  }

  // Disciplinary, Requests, Certificates, Communications
  getDisciplinaryRecords(filter: {
    collegeId?: string | null;
    studentId?: string | null;
    status?: DisciplinaryStatus | null;
    searchTerm?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<StudentDisciplinaryRecord>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.studentId) params = params.set('studentId', filter.studentId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<StudentDisciplinaryRecord>>('/students/disciplinary', { params });
  }

  createDisciplinaryRecord(
    studentId: string,
    payload: {
      collegeId?: string | null;
      title: string;
      description: string;
      incidentDate: string;
      severity: DisciplinarySeverity;
      actionTaken?: string | null;
    }
  ): Observable<StudentDisciplinaryRecord> {
    return this.api.post<StudentDisciplinaryRecord, typeof payload>(
      `/students/${studentId}/disciplinary`,
      payload
    );
  }

  updateDisciplinaryRecord(
    recordId: string,
    payload: { collegeId?: string | null; status: DisciplinaryStatus; actionTaken?: string | null }
  ): Observable<StudentDisciplinaryRecord> {
    return this.api.put<StudentDisciplinaryRecord, typeof payload>(
      `/students/disciplinary/${recordId}`,
      payload
    );
  }

  getRequests(filter: {
    collegeId?: string | null;
    studentId?: string | null;
    status?: StudentRequestStatus | null;
    searchTerm?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<StudentRequestItem>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.studentId) params = params.set('studentId', filter.studentId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<StudentRequestItem>>('/students/requests', { params });
  }

  createRequest(
    studentId: string,
    payload: {
      collegeId?: string | null;
      category: StudentRequestCategory;
      priority: StudentRequestPriority;
      subject: string;
      description: string;
    }
  ): Observable<StudentRequestItem> {
    return this.api.post<StudentRequestItem, typeof payload>(
      `/students/${studentId}/requests`,
      payload
    );
  }

  updateRequestStatus(
    requestId: string,
    payload: {
      collegeId?: string | null;
      status: StudentRequestStatus;
      resolutionNotes?: string | null;
      assignedTo?: string | null;
    }
  ): Observable<StudentRequestItem> {
    return this.api.put<StudentRequestItem, typeof payload>(
      `/students/requests/${requestId}`,
      payload
    );
  }

  getCertificates(filter: {
    collegeId?: string | null;
    studentId?: string | null;
    status?: CertificateStatus | null;
    searchTerm?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<StudentCertificate>> {
    let params = new HttpParams();
    if (filter.collegeId) params = params.set('collegeId', filter.collegeId);
    if (filter.studentId) params = params.set('studentId', filter.studentId);
    if (filter.status) params = params.set('status', filter.status);
    if (filter.searchTerm) params = params.set('searchTerm', filter.searchTerm);
    params = params.set('pageNumber', filter.pageNumber ?? 1);
    params = params.set('pageSize', filter.pageSize ?? 20);
    return this.api.get<PagedResponse<StudentCertificate>>('/students/certificates', { params });
  }

  issueCertificate(
    studentId: string,
    payload: {
      collegeId?: string | null;
      certificateType: CertificateType;
      title: string;
      purpose: string;
      documentTemplateId?: string | null;
      customBody?: string | null;
    }
  ): Observable<StudentCertificate> {
    return this.api.post<StudentCertificate, typeof payload>(
      `/students/${studentId}/certificates`,
      payload
    );
  }

  revokeCertificate(
    certificateId: string,
    collegeId: string | null | undefined,
    reason: string
  ): Observable<StudentCertificate> {
    return this.api.post<StudentCertificate, { collegeId?: string | null; reason: string }>(
      `/students/certificates/${certificateId}/revoke`,
      { collegeId, reason }
    );
  }

  getCommunications(studentId: string, collegeId?: string | null): Observable<StudentCommunication[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentCommunication[]>(`/students/${studentId}/communications`, { params });
  }

  sendCommunication(
    studentId: string,
    payload: {
      collegeId?: string | null;
      channel: CommunicationChannel;
      subject: string;
      messageBody: string;
    }
  ): Observable<StudentCommunication> {
    return this.api.post<StudentCommunication, typeof payload>(
      `/students/${studentId}/communications`,
      payload
    );
  }

  // Student Portal Self-Service & Staff Portal Records Management
  getPortalDashboard(studentId?: string | null, collegeId?: string | null): Observable<StudentPortalDashboard> {
    let params = new HttpParams();
    if (studentId) params = params.set('studentId', studentId);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentPortalDashboard>('/student-portal/dashboard', { params });
  }

  submitSelfRequest(payload: {
    category: StudentRequestCategory;
    priority: StudentRequestPriority;
    subject: string;
    description: string;
  }): Observable<StudentRequestItem> {
    return this.api.post<StudentRequestItem, typeof payload>('/student-portal/requests', payload);
  }

  cancelSelfRequest(requestId: string): Observable<StudentRequestItem> {
    return this.api.post<StudentRequestItem, Record<string, never>>(
      `/student-portal/requests/${requestId}/cancel`,
      {}
    );
  }

  submitAssignment(assignmentId: string, submissionNotes: string): Observable<StudentAssignment> {
    return this.api.post<StudentAssignment, { submissionNotes: string }>(
      `/student-portal/assignments/${assignmentId}/submit`,
      { submissionNotes }
    );
  }

  markNotificationRead(communicationId: string): Observable<void> {
    return this.api.post<void, Record<string, never>>(
      `/student-portal/notifications/${communicationId}/read`,
      {}
    );
  }

  updateSelfProfile(payload: {
    phoneNumber: string;
    alternatePhone?: string | null;
    addressLine1: string;
    addressLine2?: string | null;
    city: string;
    state: string;
    country: string;
    postalCode?: string | null;
  }): Observable<StudentDetail> {
    return this.api.put<StudentDetail, typeof payload>('/student-portal/profile', payload);
  }

  downloadOwnDocument(documentId: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/student-portal/documents/${documentId}/download`, {
      responseType: 'blob',
      withCredentials: true
    });
  }

  createTimetableEntry(payload: {
    collegeId?: string | null;
    courseId: string;
    branchId?: string | null;
    sectionId?: string | null;
    semesterId?: string | null;
    subjectId?: string | null;
    subjectName: string;
    facultyName: string;
    roomLabel?: string | null;
    dayOfWeek: number;
    startTime: string;
    endTime: string;
    sessionType: string;
  }): Observable<StudentTimetableEntry> {
    return this.api.post<StudentTimetableEntry, typeof payload>('/student-portal/timetable', payload);
  }

  createExamSchedule(payload: {
    collegeId?: string | null;
    courseId: string;
    semesterId?: string | null;
    subjectId?: string | null;
    examName: string;
    subjectName: string;
    examType: string;
    examDate: string;
    startTime: string;
    endTime: string;
    hallOrRoom?: string | null;
    seatNumber?: string | null;
    maxMarks: number;
  }): Observable<StudentExamSchedule> {
    return this.api.post<StudentExamSchedule, typeof payload>('/student-portal/exams', payload);
  }

  createAssignment(
    studentId: string,
    payload: {
      collegeId?: string | null;
      subjectId?: string | null;
      subjectName: string;
      title: string;
      description: string;
      dueAtUtc: string;
      maxScore: number;
    }
  ): Observable<StudentAssignment> {
    return this.api.post<StudentAssignment, typeof payload>(
      `/student-portal/students/${studentId}/assignments`,
      payload
    );
  }

  gradeAssignment(
    assignmentId: string,
    payload: { collegeId?: string | null; score: number; feedback?: string | null }
  ): Observable<StudentAssignment> {
    return this.api.put<StudentAssignment, typeof payload>(
      `/student-portal/assignments/${assignmentId}/grade`,
      payload
    );
  }

  getStudentFees(studentId: string, collegeId?: string | null): Observable<StudentFeeSummary> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentFeeSummary>(`/student-portal/students/${studentId}/fees`, { params });
  }

  createFeeItem(
    studentId: string,
    payload: {
      collegeId?: string | null;
      academicYearId?: string | null;
      semesterId?: string | null;
      feeCode: string;
      title: string;
      category: string;
      amount: number;
      currencyCode?: string | null;
      dueDate: string;
    }
  ): Observable<StudentFeeItem> {
    return this.api.post<StudentFeeItem, typeof payload>(
      `/student-portal/students/${studentId}/fees`,
      payload
    );
  }

  recordFeePayment(
    studentId: string,
    payload: {
      collegeId?: string | null;
      feeItemId: string;
      amount: number;
      paymentMethod: string;
      transactionReference: string;
      notes?: string | null;
    }
  ): Observable<StudentFeePayment> {
    return this.api.post<StudentFeePayment, typeof payload>(
      `/student-portal/students/${studentId}/fee-payments`,
      payload
    );
  }

  getStudentLibraryLoans(studentId: string, collegeId?: string | null): Observable<StudentLibraryLoan[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<StudentLibraryLoan[]>(
      `/student-portal/students/${studentId}/library-loans`,
      { params }
    );
  }

  createLibraryLoan(
    studentId: string,
    payload: {
      collegeId?: string | null;
      bookCode: string;
      bookTitle: string;
      author: string;
      isbn?: string | null;
      dueDate?: string | null;
    }
  ): Observable<StudentLibraryLoan> {
    return this.api.post<StudentLibraryLoan, typeof payload>(
      `/student-portal/students/${studentId}/library-loans`,
      payload
    );
  }

  returnLibraryLoan(
    loanId: string,
    payload: { collegeId?: string | null; returnedDate?: string | null; fineAmount: number }
  ): Observable<StudentLibraryLoan> {
    return this.api.post<StudentLibraryLoan, typeof payload>(
      `/student-portal/library-loans/${loanId}/return`,
      payload
    );
  }
}
