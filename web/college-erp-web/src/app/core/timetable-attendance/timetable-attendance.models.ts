export type TimetableStatus = 'Draft' | 'Published' | 'Archived';
export type TimetableSlotKind = 'Lecture' | 'Lab' | 'Tutorial' | 'Practical' | 'Seminar' | 'Break';
export type TimetableChangeType =
  | 'SlotAdded'
  | 'SlotUpdated'
  | 'SlotRemoved'
  | 'RoomChanged'
  | 'SubstituteAssigned'
  | 'Published'
  | 'VersionCreated';

export type AttendanceCaptureMethod = 'Manual' | 'Bulk' | 'QrCode' | 'Biometric';
export type AttendanceSessionApprovalStatus = 'PendingApproval' | 'Approved' | 'Rejected' | 'Locked';
export type AttendanceCorrectionStatus = 'Pending' | 'Approved' | 'Rejected';
export type ShortageAlertSeverity = 'Warning' | 'Critical' | 'DebarmentRisk';
export type BiometricProviderType = 'ZKTeco' | 'Hikvision' | 'Suprema' | 'GenericWebhook';
export type BiometricSyncStatus = 'Active' | 'Paused' | 'Error';
export type StudentSessionAttendanceStatus = 'Present' | 'Absent' | 'Late' | 'Excused';

export interface TimetableScheduleListItem {
  id: string;
  tenantId: string;
  code: string;
  title: string;
  academicYearId: string;
  academicYearName: string;
  semesterId: string;
  semesterName: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  effectiveFrom: string;
  effectiveTo?: string | null;
  currentVersionNumber: number;
  status: TimetableStatus;
  entryCount: number;
  totalWeeklyHours: number;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
}

export interface TimetableEntry {
  id: string;
  timetableScheduleId: string;
  versionNumber: number;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  durationHours: number;
  slotKind: TimetableSlotKind;
  subjectId?: string | null;
  subjectCode?: string | null;
  subjectName: string;
  facultyMemberId?: string | null;
  facultyName?: string | null;
  classroomId?: string | null;
  classroomName?: string | null;
  roomLabel?: string | null;
  isLabSession: boolean;
  labBatchLabel?: string | null;
  notes?: string | null;
}

export interface TimetableVersionSnapshot {
  id: string;
  versionNumber: number;
  statusAtSnapshot: TimetableStatus;
  summaryNotes: string;
  slotCount: number;
  capturedBy: string;
  capturedAtUtc: string;
}

export interface TimetableChangeLog {
  id: string;
  timetableScheduleId: string;
  timetableEntryId?: string | null;
  versionNumber: number;
  changeType: TimetableChangeType;
  summary: string;
  previousDetails?: string | null;
  newDetails?: string | null;
  changedBy: string;
  changedAtUtc: string;
}

export interface TimetableSubstitution {
  id: string;
  timetableScheduleId: string;
  scheduleTitle: string;
  timetableEntryId: string;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  subjectName: string;
  substitutionDate: string;
  originalFacultyId: string;
  originalFacultyName: string;
  substituteFacultyId: string;
  substituteFacultyName: string;
  overrideClassroomId?: string | null;
  overrideRoomLabel?: string | null;
  reason: string;
  status: string;
}

export interface TimetableScheduleDetail {
  id: string;
  tenantId: string;
  code: string;
  title: string;
  academicYearId: string;
  academicYearName: string;
  semesterId: string;
  semesterName: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  effectiveFrom: string;
  effectiveTo?: string | null;
  currentVersionNumber: number;
  status: TimetableStatus;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
  notes?: string | null;
  entries: TimetableEntry[];
  versions: TimetableVersionSnapshot[];
  changeLogs: TimetableChangeLog[];
  substitutions: TimetableSubstitution[];
}

export interface TimetableConflict {
  severity: 'Error' | 'Warning';
  conflictType: string;
  message: string;
  conflictingEntityName?: string | null;
}

export interface FacultyAvailabilitySlot {
  id: string;
  facultyMemberId: string;
  facultyName: string;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
  preferenceNote?: string | null;
}

export interface RoomAvailability {
  classroomId: string;
  buildingName: string;
  roomNumber: string;
  roomName: string;
  roomType: string;
  seatingCapacity: number;
  isLabCapable: boolean;
  isAvailableForSlot: boolean;
  occupiedBySummary?: string | null;
}

export interface ResolvedTimetableView {
  viewType: string;
  targetId: string;
  targetName: string;
  entries: TimetableEntry[];
  upcomingSubstitutions: TimetableSubstitution[];
}

export interface AttendanceRuleConfig {
  id: string;
  courseId?: string | null;
  courseName?: string | null;
  ruleName: string;
  minimumAttendancePercentage: number;
  warningThresholdPercentage: number;
  criticalThresholdPercentage: number;
  lateGraceMinutes: number;
  lateCountWeight: number;
  lateToAbsentConversionCount: number;
  requireSessionApproval: boolean;
  allowQrCheckIn: boolean;
  qrTokenExpiryMinutes: number;
  autoNotifyParentsOnAbsence: boolean;
  autoNotifyParentsOnShortage: boolean;
  correctionWindowDays: number;
  isDefault: boolean;
  isActive: boolean;
}

export interface AttendanceSessionListItem {
  id: string;
  timetableEntryId?: string | null;
  academicYearId: string;
  semesterId: string;
  semesterName: string;
  courseId: string;
  courseName: string;
  sectionId?: string | null;
  sectionName?: string | null;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  facultyMemberId: string;
  facultyName: string;
  classroomId?: string | null;
  roomLabel?: string | null;
  sessionDate: string;
  startTime: string;
  endTime: string;
  topicCovered: string;
  captureMethod: AttendanceCaptureMethod;
  approvalStatus: AttendanceSessionApprovalStatus;
  isQrActive: boolean;
  qrExpiresAtUtc?: string | null;
  presentCount: number;
  absentCount: number;
  lateCount: number;
  excusedCount: number;
  attendanceRatePercentage: number;
}

export interface AttendanceRecord {
  id: string;
  sessionId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  rollNumber?: string | null;
  courseRegistrationId?: string | null;
  status: StudentSessionAttendanceStatus;
  captureMethod: AttendanceCaptureMethod;
  markedAtUtc: string;
  markedBy: string;
  lateByMinutes?: number | null;
  remarks?: string | null;
  parentNotified: boolean;
  parentNotifiedAtUtc?: string | null;
}

export interface AttendanceSessionDetail {
  session: AttendanceSessionListItem;
  qrCodeToken?: string | null;
  approvedBy?: string | null;
  approvedAtUtc?: string | null;
  approvalNotes?: string | null;
  records: AttendanceRecord[];
}

export interface QrAttendanceSession {
  sessionId: string;
  subjectName: string;
  sessionDate: string;
  startTime: string;
  endTime: string;
  qrCodeToken: string;
  expiresAtUtc: string;
  isQrActive: boolean;
}

export interface QrCheckInResult {
  sessionId: string;
  studentId: string;
  studentName: string;
  subjectName: string;
  recordedStatus: StudentSessionAttendanceStatus;
  lateByMinutes?: number | null;
  markedAtUtc: string;
  message: string;
}

export interface BiometricDevice {
  id: string;
  deviceCode: string;
  deviceName: string;
  providerType: BiometricProviderType;
  locationLabel: string;
  classroomId?: string | null;
  classroomName?: string | null;
  endpointUrl?: string | null;
  status: BiometricSyncStatus;
  lastSyncAtUtc?: string | null;
  lastSyncMessage?: string | null;
  totalPunchesProcessed: number;
}

export interface BiometricPunchLog {
  id: string;
  deviceId: string;
  deviceCode: string;
  externalPunchId: string;
  personIdentifier: string;
  matchedStudentId?: string | null;
  matchedStudentName?: string | null;
  matchedSessionId?: string | null;
  punchedAtUtc: string;
  direction: string;
  processed: boolean;
  processingOutcome: string;
}

export interface BiometricIngestionResult {
  deviceId: string;
  receivedCount: number;
  newlyProcessedCount: number;
  duplicateSkippedCount: number;
  unmatchedCount: number;
  logs: BiometricPunchLog[];
}

export interface AttendanceCorrection {
  id: string;
  sessionId: string;
  attendanceRecordId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  subjectName: string;
  sessionDate: string;
  requestNumber: string;
  currentStatus: StudentSessionAttendanceStatus;
  requestedStatus: StudentSessionAttendanceStatus;
  reason: string;
  supportingNotes?: string | null;
  requestedBy: string;
  status: AttendanceCorrectionStatus;
  reviewedBy?: string | null;
  reviewedAtUtc?: string | null;
  reviewerComments?: string | null;
  createdAtUtc: string;
}

export interface AttendanceShortageAlert {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  email: string;
  subjectId?: string | null;
  subjectName?: string | null;
  semesterId?: string | null;
  currentPercentage: number;
  requiredPercentage: number;
  severity: ShortageAlertSeverity;
  message: string;
  isAcknowledged: boolean;
  parentNotified: boolean;
  parentNotifiedAtUtc?: string | null;
  generatedAtUtc: string;
}

export interface AttendanceCalendarDay {
  date: string;
  sessionsCount: number;
  presentCount: number;
  lateCount: number;
  absentCount: number;
  excusedCount: number;
  attendancePercentage: number;
}

export interface SubjectAttendanceStat {
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  sessionsCount: number;
  presentOrExcusedCount: number;
  lateCount: number;
  absentCount: number;
  attendancePercentage: number;
}

export interface AttendanceAnalytics {
  collegeId: string;
  collegeName: string;
  totalSessions: number;
  approvedSessions: number;
  pendingApprovalSessions: number;
  totalAttendanceMarks: number;
  overallAttendancePercentage: number;
  absenceMarksCount: number;
  lateMarksCount: number;
  pendingCorrectionsCount: number;
  activeShortageAlertsCount: number;
  parentNotificationsSentCount: number;
  calendarDays: AttendanceCalendarDay[];
  bySubject: SubjectAttendanceStat[];
  shortageAlerts: AttendanceShortageAlert[];
}

export interface StudentPersonalAttendance {
  studentId: string;
  studentIdNumber: string;
  fullName: string;
  overallAttendancePercentage: number;
  requiredMinimumPercentage: number;
  bySubject: SubjectAttendanceStat[];
  calendarDays: AttendanceCalendarDay[];
  recentRecords: AttendanceRecord[];
  correctionRequests: AttendanceCorrection[];
  shortageAlerts: AttendanceShortageAlert[];
}
