export type FacultyStatus =
  | 'Onboarding'
  | 'Active'
  | 'OnLeave'
  | 'Sabbatical'
  | 'Suspended'
  | 'Resigned'
  | 'Retired';

export type EmploymentType =
  | 'FullTime'
  | 'PartTime'
  | 'Visiting'
  | 'Adjunct'
  | 'Contract'
  | 'Emeritus';

export type FacultyDesignation =
  | 'Professor'
  | 'AssociateProfessor'
  | 'AssistantProfessor'
  | 'SeniorLecturer'
  | 'Lecturer'
  | 'LabInstructor'
  | 'DepartmentHead'
  | 'Dean';

export type FacultyDocumentStatus = 'Pending' | 'Verified' | 'Rejected' | 'Expired';
export type FacultyAttendanceStatus = 'Present' | 'Absent' | 'Late' | 'HalfDay' | 'OnLeave' | 'OnDuty';
export type FacultyLeaveType =
  | 'Casual'
  | 'Sick'
  | 'Earned'
  | 'MaternityPaternity'
  | 'AcademicDuty'
  | 'Conference'
  | 'Sabbatical'
  | 'Unpaid';
export type LeaveRequestStatus = 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
export type SubstitutionStatus =
  | 'Requested'
  | 'Assigned'
  | 'Accepted'
  | 'Declined'
  | 'Completed'
  | 'Cancelled';
export type ExamDutyRole =
  | 'Invigilator'
  | 'ChiefSuperintendent'
  | 'PaperSetter'
  | 'Evaluator'
  | 'ExternalExaminer'
  | 'PracticalExaminer';
export type PerformanceRecordType =
  | 'AnnualAppraisal'
  | 'TeachingAudit'
  | 'ResearchPublication'
  | 'GrantAward'
  | 'PeerObservation'
  | 'Commendation'
  | 'AdvisoryNote';
export type PerformanceReviewStatus = 'Draft' | 'Submitted' | 'Acknowledged' | 'Finalized';
export type StudentSessionAttendanceStatus = 'Present' | 'Absent' | 'Late' | 'Excused';

export interface FacultyListItem {
  id: string;
  tenantId: string;
  employeeCode: string;
  fullName: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  primaryDepartmentId?: string | null;
  primaryDepartmentName?: string | null;
  designation: FacultyDesignation;
  employmentType: EmploymentType;
  specialization?: string | null;
  joiningDate: string;
  maxWeeklyHours: number;
  allocatedWeeklyHours: number;
  assignedSubjectsCount: number;
  assignedClassesCount: number;
  status: FacultyStatus;
  onboardingCompleted: boolean;
  userId?: string | null;
}

export interface FacultyQualification {
  id: string;
  degreeName: string;
  fieldOfStudy: string;
  institution: string;
  universityOrBoard?: string | null;
  completionYear: number;
  gradeOrHonors?: string | null;
  isHighestQualification: boolean;
}

export interface FacultyEmploymentHistory {
  id: string;
  organizationName: string;
  roleTitle: string;
  departmentName?: string | null;
  startDate: string;
  endDate?: string | null;
  isCurrent: boolean;
  responsibilities?: string | null;
}

export interface FacultyDepartmentAssignment {
  id: string;
  departmentId: string;
  departmentName: string;
  roleTitle: string;
  isPrimary: boolean;
  effectiveFrom: string;
  effectiveTo?: string | null;
  isActive: boolean;
}

export interface FacultyDocument {
  id: string;
  documentCategory: string;
  documentName: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: FacultyDocumentStatus;
  verificationNotes?: string | null;
  verifiedBy?: string | null;
  verifiedAtUtc?: string | null;
  expiresOn?: string | null;
  createdAtUtc: string;
}

export interface FacultyDetail {
  id: string;
  tenantId: string;
  userId?: string | null;
  linkedUserEmail?: string | null;
  employeeCode: string;
  firstName: string;
  middleName?: string | null;
  lastName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  alternatePhone?: string | null;
  dateOfBirth?: string | null;
  gender: string;
  photoUrl?: string | null;
  addressLine1: string;
  city: string;
  state: string;
  country: string;
  postalCode?: string | null;
  campusId?: string | null;
  campusName?: string | null;
  primaryDepartmentId?: string | null;
  primaryDepartmentName?: string | null;
  designation: FacultyDesignation;
  employmentType: EmploymentType;
  specialization?: string | null;
  joiningDate: string;
  probationEndDate?: string | null;
  relievingDate?: string | null;
  maxWeeklyHours: number;
  allocatedWeeklyHours: number;
  officeLocation?: string | null;
  status: FacultyStatus;
  onboardingCompleted: boolean;
  statusReason?: string | null;
  qualifications: FacultyQualification[];
  employmentHistories: FacultyEmploymentHistory[];
  departmentAssignments: FacultyDepartmentAssignment[];
  documents: FacultyDocument[];
}

export interface FacultyWorkloadSummary {
  facultyMemberId: string;
  employeeCode: string;
  fullName: string;
  departmentName?: string | null;
  designation: FacultyDesignation;
  maxWeeklyHours: number;
  allocatedWeeklyHours: number;
  timetableHours: number;
  assignedSubjectsCount: number;
  assignedSectionsCount: number;
  utilizationPercentage: number;
  isOverloaded: boolean;
}

export interface FacultyReport {
  collegeId: string;
  collegeName: string;
  totalFaculty: number;
  activeFaculty: number;
  onboardingFaculty: number;
  onLeaveOrSabbaticalFaculty: number;
  averageWeeklyWorkloadHours: number;
  averageWorkloadUtilizationPercentage: number;
  overloadedFacultyCount: number;
  pendingLeaveRequestsCount: number;
  activeSubstitutionsCount: number;
  attendanceRatePercentage: number;
  averagePerformanceScore?: number | null;
  byStatus: { status: FacultyStatus; label: string; count: number }[];
  byDepartment: { departmentId?: string | null; departmentName: string; count: number }[];
  workloadRows: FacultyWorkloadSummary[];
}

export interface FacultySubjectAllocation {
  id: string;
  facultyMemberId: string;
  facultyName: string;
  academicYearId: string;
  academicYearName: string;
  semesterId?: string | null;
  semesterName?: string | null;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  sectionId?: string | null;
  sectionName?: string | null;
  weeklyHours: number;
  isPrimaryInstructor: boolean;
  isActive: boolean;
}

export interface FacultyClassAllocation {
  id: string;
  facultyMemberId: string;
  facultyName: string;
  academicYearId: string;
  academicYearName: string;
  semesterId?: string | null;
  semesterName?: string | null;
  sectionId: string;
  sectionName: string;
  roleLabel: string;
  isClassAdvisor: boolean;
  isActive: boolean;
}

export interface FacultyTimetableSlot {
  id: string;
  facultyMemberId: string;
  facultyName: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  semesterId?: string | null;
  semesterName?: string | null;
  subjectId?: string | null;
  subjectName: string;
  roomLabel?: string | null;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  durationHours: number;
  sessionType: string;
}

export interface FacultyAttendanceRecord {
  id: string;
  facultyMemberId: string;
  employeeCode: string;
  facultyName: string;
  attendanceDate: string;
  status: FacultyAttendanceStatus;
  checkInTime?: string | null;
  checkOutTime?: string | null;
  hoursWorked: number;
  remarks?: string | null;
  markedBy: string;
}

export interface FacultyLeaveRequest {
  id: string;
  facultyMemberId: string;
  employeeCode: string;
  facultyName: string;
  requestNumber: string;
  leaveType: FacultyLeaveType;
  startDate: string;
  endDate: string;
  totalDays: number;
  reason: string;
  status: LeaveRequestStatus;
  reviewerComments?: string | null;
  reviewedBy?: string | null;
  reviewedAtUtc?: string | null;
}

export interface FacultySubstitution {
  id: string;
  originalFacultyId: string;
  originalFacultyName: string;
  substituteFacultyId: string;
  substituteFacultyName: string;
  leaveRequestId?: string | null;
  subjectId?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  subjectName: string;
  substitutionDate: string;
  startTime: string;
  endTime: string;
  roomLabel?: string | null;
  reason: string;
  status: SubstitutionStatus;
  substituteNotes?: string | null;
}

export interface FacultyExamResponsibility {
  id: string;
  facultyMemberId: string;
  facultyName: string;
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
  isCompleted: boolean;
}

export interface FacultyAnnouncement {
  id: string;
  departmentId?: string | null;
  departmentName?: string | null;
  targetFacultyMemberId?: string | null;
  targetFacultyName?: string | null;
  title: string;
  messageBody: string;
  category: string;
  priority: string;
  publishedBy: string;
  publishedAtUtc: string;
  isPinned: boolean;
  isRead: boolean;
}

export interface FacultyPerformanceRecord {
  id: string;
  facultyMemberId: string;
  facultyName: string;
  academicYearId?: string | null;
  academicYearName?: string | null;
  recordType: PerformanceRecordType;
  reviewPeriodLabel: string;
  title: string;
  summary: string;
  score?: number | null;
  maxScore?: number | null;
  ratingLabel?: string | null;
  status: PerformanceReviewStatus;
  reviewedBy: string;
  recordedDate: string;
}

export interface FacultyCalendarItem {
  id: string;
  title: string;
  category: string;
  startDate: string;
  endDate?: string | null;
  description?: string | null;
  isHoliday: boolean;
}

export interface FacultyStudentListItem {
  studentId: string;
  courseRegistrationId?: string | null;
  studentIdNumber: string;
  rollNumber?: string | null;
  fullName: string;
  email: string;
  courseName: string;
  sectionName?: string | null;
  currentAttendancePercentage?: number | null;
  internalMarks?: number | null;
  externalMarks?: number | null;
  totalMarks?: number | null;
  letterGrade?: string | null;
  gradePoints?: number | null;
  registrationStatus: string;
}

export interface ClassAttendanceSession {
  id: string;
  facultyMemberId: string;
  subjectId: string;
  subjectName: string;
  semesterId: string;
  semesterName: string;
  sectionId?: string | null;
  sectionName?: string | null;
  sessionDate: string;
  startTime: string;
  endTime: string;
  topicCovered: string;
  presentCount: number;
  absentCount: number;
  lateCount: number;
}

export interface FacultyStudentAssignment {
  assignmentId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  subjectName: string;
  title: string;
  dueAtUtc: string;
  maxScore: number;
  status: string;
  submittedAtUtc?: string | null;
  submissionNotes?: string | null;
  score?: number | null;
  feedback?: string | null;
}

export interface FacultyPortalOverview {
  facultyMemberId: string;
  employeeCode: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  collegeName: string;
  primaryDepartmentName?: string | null;
  designation: FacultyDesignation;
  employmentType: EmploymentType;
  officeLocation?: string | null;
  status: FacultyStatus;
  todaysClassesCount: number;
  assignedSubjectsCount: number;
  assignedClassesCount: number;
  totalAssignedStudentsCount: number;
  allocatedWeeklyHours: number;
  maxWeeklyHours: number;
  upcomingExamDutiesCount: number;
  pendingLeaveRequestsCount: number;
  activeSubstitutionsCount: number;
  unreadAnnouncementsCount: number;
}

export interface FacultyPortalDashboard {
  hasLinkedFacultyProfile: boolean;
  emptyStateMessage?: string | null;
  overview?: FacultyPortalOverview | null;
  profile?: FacultyDetail | null;
  todaysClasses: FacultyTimetableSlot[];
  weeklyTimetable: FacultyTimetableSlot[];
  assignedSubjects: FacultySubjectAllocation[];
  assignedClasses: FacultyClassAllocation[];
  examResponsibilities: FacultyExamResponsibility[];
  leaveRequests: FacultyLeaveRequest[];
  substitutions: FacultySubstitution[];
  notifications: FacultyAnnouncement[];
  academicCalendar: FacultyCalendarItem[];
}
