import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { PagedResponse } from '@core/models/pagination.model';
import { ApiClientService } from '@core/services/api-client.service';
import {
  AttendanceAnalytics,
  AttendanceCaptureMethod,
  AttendanceCorrection,
  AttendanceRuleConfig,
  AttendanceSessionApprovalStatus,
  AttendanceSessionDetail,
  AttendanceSessionListItem,
  AttendanceShortageAlert,
  BiometricDevice,
  BiometricIngestionResult,
  BiometricProviderType,
  BiometricPunchLog,
  BiometricSyncStatus,
  FacultyAvailabilitySlot,
  QrAttendanceSession,
  QrCheckInResult,
  ResolvedTimetableView,
  RoomAvailability,
  StudentPersonalAttendance,
  StudentSessionAttendanceStatus,
  TimetableConflict,
  TimetableEntry,
  TimetableScheduleDetail,
  TimetableScheduleListItem,
  TimetableSlotKind,
  TimetableStatus,
  TimetableSubstitution
} from './timetable-attendance.models';

@Injectable({ providedIn: 'root' })
export class TimetableAttendanceApiService {
  private readonly api = inject(ApiClientService);
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getSchedules(filters: {
    collegeId?: string | null;
    academicYearId?: string | null;
    semesterId?: string | null;
    courseId?: string | null;
    sectionId?: string | null;
    status?: TimetableStatus | null;
    searchTerm?: string;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<TimetableScheduleListItem>> {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => {
      if (v !== null && v !== undefined && v !== '') {
        params = params.set(k, String(v));
      }
    });
    return this.api.get<PagedResponse<TimetableScheduleListItem>>('/timetables', { params });
  }

  getScheduleDetail(scheduleId: string, collegeId?: string | null): Observable<TimetableScheduleDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<TimetableScheduleDetail>(`/timetables/${scheduleId}`, { params });
  }

  createSchedule(payload: {
    collegeId?: string | null;
    code?: string | null;
    title: string;
    academicYearId: string;
    semesterId: string;
    courseId: string;
    branchId?: string | null;
    sectionId?: string | null;
    effectiveFrom: string;
    effectiveTo?: string | null;
    notes?: string | null;
  }): Observable<TimetableScheduleDetail> {
    return this.api.post<TimetableScheduleDetail>('/timetables', payload);
  }

  checkConflicts(payload: {
    collegeId?: string | null;
    timetableScheduleId: string;
    excludeEntryId?: string | null;
    dayOfWeek: string;
    startTime: string;
    endTime: string;
    slotKind: TimetableSlotKind;
    facultyMemberId?: string | null;
    classroomId?: string | null;
    isLabSession: boolean;
  }): Observable<TimetableConflict[]> {
    return this.api.post<TimetableConflict[]>('/timetables/check-conflicts', payload);
  }

  addEntry(
    scheduleId: string,
    payload: {
      collegeId?: string | null;
      dayOfWeek: string;
      startTime: string;
      endTime: string;
      slotKind: TimetableSlotKind;
      subjectId?: string | null;
      subjectName: string;
      facultyMemberId?: string | null;
      classroomId?: string | null;
      roomLabel?: string | null;
      isLabSession: boolean;
      labBatchLabel?: string | null;
      notes?: string | null;
    }
  ): Observable<TimetableEntry> {
    return this.api.post<TimetableEntry>(`/timetables/${scheduleId}/entries`, payload);
  }

  deleteEntry(entryId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/timetables/entries/${entryId}`, { params });
  }

  publishSchedule(
    scheduleId: string,
    payload: { collegeId?: string | null; summaryNotes?: string | null; syncToPortals?: boolean }
  ): Observable<TimetableScheduleDetail> {
    return this.api.post<TimetableScheduleDetail>(`/timetables/${scheduleId}/publish`, payload);
  }

  createNewVersion(
    scheduleId: string,
    payload: { collegeId?: string | null; summaryNotes?: string | null }
  ): Observable<TimetableScheduleDetail> {
    return this.api.post<TimetableScheduleDetail>(`/timetables/${scheduleId}/new-version`, payload);
  }

  archiveSchedule(scheduleId: string, collegeId?: string | null): Observable<TimetableScheduleDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.post<TimetableScheduleDetail>(`/timetables/${scheduleId}/archive`, {}, { params });
  }

  getFacultyAvailability(
    collegeId?: string | null,
    facultyMemberId?: string | null
  ): Observable<FacultyAvailabilitySlot[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<FacultyAvailabilitySlot[]>('/timetables/faculty-availability', { params });
  }

  upsertFacultyAvailability(payload: {
    collegeId?: string | null;
    facultyMemberId: string;
    dayOfWeek: string;
    startTime: string;
    endTime: string;
    isAvailable: boolean;
    preferenceNote?: string | null;
  }): Observable<FacultyAvailabilitySlot> {
    return this.api.post<FacultyAvailabilitySlot>('/timetables/faculty-availability', payload);
  }

  deleteFacultyAvailability(availabilityId: string, collegeId?: string | null): Observable<void> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.delete<void>(`/timetables/faculty-availability/${availabilityId}`, { params });
  }

  createSubstitution(payload: {
    collegeId?: string | null;
    timetableScheduleId: string;
    timetableEntryId: string;
    substitutionDate: string;
    substituteFacultyId: string;
    overrideClassroomId?: string | null;
    overrideRoomLabel?: string | null;
    reason: string;
  }): Observable<TimetableSubstitution> {
    return this.api.post<TimetableSubstitution>('/timetables/substitutions', payload);
  }

  getRoomAvailability(
    collegeId: string | null | undefined,
    dayOfWeek: string,
    startTime: string,
    endTime: string
  ): Observable<RoomAvailability[]> {
    let params = new HttpParams()
      .set('dayOfWeek', dayOfWeek)
      .set('startTime', startTime)
      .set('endTime', endTime);
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<RoomAvailability[]>('/timetables/room-availability', { params });
  }

  getStudentTimetableView(collegeId?: string | null, studentId?: string | null): Observable<ResolvedTimetableView> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<ResolvedTimetableView>('/timetables/student-view', { params });
  }

  getFacultyTimetableView(collegeId?: string | null, facultyMemberId?: string | null): Observable<ResolvedTimetableView> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (facultyMemberId) params = params.set('facultyMemberId', facultyMemberId);
    return this.api.get<ResolvedTimetableView>('/timetables/faculty-view', { params });
  }

  // Attendance APIs
  getRules(collegeId?: string | null): Observable<AttendanceRuleConfig[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<AttendanceRuleConfig[]>('/attendance/rules', { params });
  }

  upsertRule(payload: Partial<AttendanceRuleConfig> & { collegeId?: string | null; ruleName: string }): Observable<AttendanceRuleConfig> {
    return this.api.post<AttendanceRuleConfig>('/attendance/rules', payload);
  }

  getSessions(filters: {
    collegeId?: string | null;
    courseId?: string | null;
    semesterId?: string | null;
    subjectId?: string | null;
    captureMethod?: AttendanceCaptureMethod | null;
    approvalStatus?: AttendanceSessionApprovalStatus | null;
    pageNumber?: number;
    pageSize?: number;
  }): Observable<PagedResponse<AttendanceSessionListItem>> {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => {
      if (v !== null && v !== undefined && v !== '') {
        params = params.set(k, String(v));
      }
    });
    return this.api.get<PagedResponse<AttendanceSessionListItem>>('/attendance/sessions', { params });
  }

  getSessionDetail(sessionId: string, collegeId?: string | null): Observable<AttendanceSessionDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<AttendanceSessionDetail>(`/attendance/sessions/${sessionId}`, { params });
  }

  createManualSession(payload: {
    collegeId?: string | null;
    timetableEntryId?: string | null;
    academicYearId: string;
    semesterId: string;
    courseId: string;
    branchId?: string | null;
    sectionId?: string | null;
    subjectId: string;
    facultyMemberId: string;
    classroomId?: string | null;
    sessionDate: string;
    startTime: string;
    endTime: string;
    topicCovered: string;
    entries: { studentId: string; status: StudentSessionAttendanceStatus; lateByMinutes?: number | null; remarks?: string | null }[];
  }): Observable<AttendanceSessionDetail> {
    return this.api.post<AttendanceSessionDetail>('/attendance/sessions/manual', payload);
  }

  createBulkSession(payload: {
    collegeId?: string | null;
    timetableEntryId?: string | null;
    academicYearId: string;
    semesterId: string;
    courseId: string;
    branchId?: string | null;
    sectionId?: string | null;
    subjectId: string;
    facultyMemberId: string;
    classroomId?: string | null;
    sessionDate: string;
    startTime: string;
    endTime: string;
    topicCovered: string;
    defaultStatus: StudentSessionAttendanceStatus;
  }): Observable<AttendanceSessionDetail> {
    return this.api.post<AttendanceSessionDetail>('/attendance/sessions/bulk', payload);
  }

  reviewSession(sessionId: string, payload: { collegeId?: string | null; approve: boolean; notes?: string | null }): Observable<AttendanceSessionDetail> {
    return this.api.post<AttendanceSessionDetail>(`/attendance/sessions/${sessionId}/review`, payload);
  }

  generateQrCode(sessionId: string, payload: { collegeId?: string | null; expiryMinutes?: number | null }): Observable<QrAttendanceSession> {
    return this.api.post<QrAttendanceSession>(`/attendance/sessions/${sessionId}/qr`, payload);
  }

  closeQrCode(sessionId: string, collegeId?: string | null): Observable<AttendanceSessionDetail> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.post<AttendanceSessionDetail>(`/attendance/sessions/${sessionId}/qr/close`, {}, { params });
  }

  checkInWithQr(payload: { collegeId?: string | null; qrCodeToken: string; studentId?: string | null }): Observable<QrCheckInResult> {
    return this.api.post<QrCheckInResult>('/attendance/qr/check-in', payload);
  }

  getBiometricDevices(collegeId?: string | null): Observable<BiometricDevice[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.get<BiometricDevice[]>('/attendance/biometric/devices', { params });
  }

  registerBiometricDevice(payload: {
    collegeId?: string | null;
    deviceCode: string;
    deviceName: string;
    providerType: BiometricProviderType;
    locationLabel: string;
    classroomId?: string | null;
    endpointUrl?: string | null;
    apiKey?: string | null;
  }): Observable<BiometricDevice> {
    return this.api.post<BiometricDevice>('/attendance/biometric/devices', payload);
  }

  updateBiometricDeviceStatus(
    deviceId: string,
    payload: { collegeId?: string | null; status: BiometricSyncStatus; notes?: string | null }
  ): Observable<BiometricDevice> {
    return this.api.put<BiometricDevice>(`/attendance/biometric/devices/${deviceId}/status`, payload);
  }

  ingestBiometricPunches(payload: {
    collegeId?: string | null;
    deviceId: string;
    punches: { externalPunchId: string; personIdentifier: string; punchedAtUtc: string; direction: string }[];
  }): Observable<BiometricIngestionResult> {
    return this.api.post<BiometricIngestionResult>('/attendance/biometric/ingest', payload);
  }

  getBiometricLogs(collegeId?: string | null, deviceId?: string | null): Observable<BiometricPunchLog[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (deviceId) params = params.set('deviceId', deviceId);
    return this.api.get<BiometricPunchLog[]>('/attendance/biometric/logs', { params });
  }

  getCorrections(collegeId?: string | null, studentId?: string | null): Observable<AttendanceCorrection[]> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<AttendanceCorrection[]>('/attendance/corrections', { params });
  }

  submitCorrection(payload: {
    collegeId?: string | null;
    attendanceRecordId: string;
    requestedStatus: StudentSessionAttendanceStatus;
    reason: string;
    supportingNotes?: string | null;
  }): Observable<AttendanceCorrection> {
    return this.api.post<AttendanceCorrection>('/attendance/corrections', payload);
  }

  reviewCorrection(
    correctionId: string,
    payload: { collegeId?: string | null; approve: boolean; comments?: string | null }
  ): Observable<AttendanceCorrection> {
    return this.api.post<AttendanceCorrection>(`/attendance/corrections/${correctionId}/review`, payload);
  }

  evaluateShortageAlerts(payload: {
    collegeId?: string | null;
    semesterId?: string | null;
    courseId?: string | null;
    notifyParents?: boolean;
  }): Observable<AttendanceShortageAlert[]> {
    return this.api.post<AttendanceShortageAlert[]>('/attendance/shortage-alerts/evaluate', payload);
  }

  acknowledgeShortageAlert(alertId: string, collegeId?: string | null): Observable<AttendanceShortageAlert> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.api.post<AttendanceShortageAlert>(`/attendance/shortage-alerts/${alertId}/acknowledge`, {}, { params });
  }

  notifyParents(collegeId?: string | null, sessionId?: string | null): Observable<{ notificationsDispatched: number }> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (sessionId) params = params.set('sessionId', sessionId);
    return this.api.post<{ notificationsDispatched: number }>('/attendance/notify-parents', {}, { params });
  }

  getAnalytics(collegeId?: string | null, courseId?: string | null): Observable<AttendanceAnalytics> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (courseId) params = params.set('courseId', courseId);
    return this.api.get<AttendanceAnalytics>('/attendance/analytics', { params });
  }

  getMyAttendance(collegeId?: string | null, studentId?: string | null): Observable<StudentPersonalAttendance> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    if (studentId) params = params.set('studentId', studentId);
    return this.api.get<StudentPersonalAttendance>('/attendance/my-attendance', { params });
  }

  exportReport(collegeId?: string | null): Observable<Blob> {
    let params = new HttpParams();
    if (collegeId) params = params.set('collegeId', collegeId);
    return this.http.get(`${this.baseUrl}/attendance/reports/export`, {
      params,
      responseType: 'blob',
      withCredentials: true
    });
  }
}
