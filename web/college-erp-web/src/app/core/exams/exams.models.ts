export type ExamCategory =
  | 'InternalAssessment'
  | 'MidTerm'
  | 'EndSemester'
  | 'Practical'
  | 'Viva'
  | 'Supplementary'
  | 'Improvement';

export type ExamCycleStatus =
  | 'Draft'
  | 'Scheduled'
  | 'InProgress'
  | 'MarksEntry'
  | 'Verified'
  | 'Published'
  | 'Closed';

export type QuestionDifficulty = 'Easy' | 'Medium' | 'Hard';
export type QuestionType = 'ShortAnswer' | 'LongAnswer' | 'MultipleChoice' | 'Numerical' | 'CaseStudy' | 'PracticalTask';
export type QuestionPaperStatus = 'Draft' | 'Moderated' | 'Approved' | 'Locked';
export type MarksEntryStatus = 'Draft' | 'Submitted' | 'Verified' | 'Approved' | 'Published';
export type ResultOutcome = 'Pass' | 'Fail' | 'Absent' | 'Withheld' | 'Pending';
export type RevaluationStatus = 'Submitted' | 'UnderReview' | 'MarksRevised' | 'NoChange' | 'Rejected';
export type BacklogStatus = 'Open' | 'RegisteredSupplementary' | 'Cleared';

export interface GradingBand {
  id: string;
  letterGrade: string;
  minPercentage: number;
  maxPercentage: number;
  gradePoints: number;
  isPassingGrade: boolean;
  performanceLabel?: string | null;
  displayOrder: number;
}

export interface GradingSystem {
  id: string;
  code: string;
  name: string;
  scaleMaxPoints: number;
  passingPercentage: number;
  passingGradePoints: number;
  isDefault: boolean;
  isActive: boolean;
  description?: string | null;
  bands: GradingBand[];
}

export interface ExamTypeConfig {
  id: string;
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
  isActive: boolean;
}

export interface ExamCycleListItem {
  id: string;
  tenantId: string;
  code: string;
  name: string;
  academicYearId: string;
  academicYearName: string;
  semesterId: string;
  semesterName: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  examTypeConfigId: string;
  examTypeName: string;
  examCategory: ExamCategory;
  gradingSystemId: string;
  gradingSystemName: string;
  startDate: string;
  endDate: string;
  minimumAttendanceForHallTicket: number;
  revaluationDeadline?: string | null;
  status: ExamCycleStatus;
  currentResultVersion: number;
  slotCount: number;
  hallTicketsCount: number;
  resultsPublishedAtUtc?: string | null;
  resultsPublishedBy?: string | null;
}

export interface ExamScheduleSlot {
  id: string;
  examCycleId: string;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  isPracticalExam: boolean;
  examDate: string;
  startTime: string;
  endTime: string;
  internalMaxMarks: number;
  externalMaxMarks: number;
  practicalMaxMarks: number;
  totalMaxMarks: number;
  passingMarks: number;
  questionPaperId?: string | null;
  questionPaperCode?: string | null;
  instructions?: string | null;
}

export interface ExamHallAllocation {
  id: string;
  examCycleId: string;
  examScheduleSlotId: string;
  subjectName: string;
  examDate: string;
  startTime: string;
  endTime: string;
  classroomId: string;
  roomLabel: string;
  allocatedCapacity: number;
  assignedSeatsCount: number;
  chiefInvigilatorFacultyId?: string | null;
  chiefInvigilatorName?: string | null;
  assistantInvigilatorFacultyId?: string | null;
  assistantInvigilatorName?: string | null;
  notes?: string | null;
}

export interface ExamSeatAssignment {
  id: string;
  examScheduleSlotId: string;
  subjectName: string;
  hallAllocationId: string;
  roomLabel: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  rollNumber?: string | null;
  seatNumber: string;
  rowNumber: number;
  columnNumber: number;
}

export type HallTicketTemplateKind = 'standard' | 'practical' | 'entrance';

export interface HallTicketSettings {
  showInstitutionLogo: boolean;
  showStudentPhoto: boolean;
  showStudentSignature: boolean;
  showAttendance: boolean;
  showEligibilityStatus: boolean;
  showExamCentre: boolean;
  showReportingTime: boolean;
  showQRCode: boolean;
  showVerificationReference: boolean;
  showFullHash: boolean;
  showInvigilatorSignature: boolean;
  showHODSignature: boolean;
  showControllerSignature: boolean;
  showOfficialSeal: boolean;
  showWatermark: boolean;
  controllerTitle: string;
}

export interface ExamHallTicket {
  id: string;
  examCycleId: string;
  examCycleName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  courseName: string;
  semesterName: string;
  ticketNumber: string;
  attendancePercentageAtIssue: number;
  isEligible: boolean;
  ineligibilityReason?: string | null;
  verificationHash: string;
  issuedAtUtc: string;
  scheduleSlots: ExamScheduleSlot[];
  seatAssignments: ExamSeatAssignment[];
  rollNumber?: string | null;
  studentPhotoUrl?: string | null;
  programName?: string | null;
  departmentName?: string | null;
  branchName?: string | null;
  academicYearName?: string;
  examTypeName?: string;
  examCategory?: ExamCategory;
  examSessionLabel?: string;
  examCentreCode?: string | null;
  examCentreAddress?: string | null;
  institutionName?: string;
  institutionAddress?: string | null;
  universityAffiliation?: string | null;
  collegeId?: string;
  institutionHasLogo?: boolean;
  isRevoked?: boolean;
  verificationReference?: string;
  documentVersion?: number;
  originalIssuedAtUtc?: string | null;
  isPostExamIssue?: boolean;
}

export interface PublicHallTicketVerificationDto {
  found: boolean;
  isValid: boolean;
  statusLabel: string;
  verificationMessage: string;
  ticketNumber: string;
  verificationReference?: string | null;
  studentName?: string | null;
  studentIdNumber?: string | null;
  rollNumber?: string | null;
  courseName?: string | null;
  semesterName?: string | null;
  examCycleName?: string | null;
  examSessionLabel?: string | null;
  institutionName?: string | null;
  isEligible: boolean;
  isRevoked: boolean;
  documentVersion: number;
  issuedAtUtc?: string | null;
  scheduledPapersCount: number;
}

export interface ExamCycleDetail {
  cycle: ExamCycleListItem;
  slots: ExamScheduleSlot[];
  hallAllocations: ExamHallAllocation[];
  seatAssignments: ExamSeatAssignment[];
  hallTickets: ExamHallTicket[];
}

export interface QuestionBankItem {
  id: string;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  unitOrTopic: string;
  questionText: string;
  questionType: QuestionType;
  difficulty: QuestionDifficulty;
  marks: number;
  bloomsLevel?: string | null;
  modelAnswer?: string | null;
  authoredByFacultyId?: string | null;
  authoredByName?: string | null;
  isActive: boolean;
}

export interface QuestionPaperQuestion {
  id: string;
  questionBankItemId: string;
  questionOrder: number;
  sectionLabel: string;
  allocatedMarks: number;
  isCompulsory: boolean;
  questionText: string;
  questionType: QuestionType;
  difficulty: QuestionDifficulty;
}

export interface QuestionPaper {
  id: string;
  examCycleId?: string | null;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  paperCode: string;
  title: string;
  setLabel?: string | null;
  totalMarks: number;
  durationMinutes: number;
  instructions?: string | null;
  status: QuestionPaperStatus;
  moderatedBy?: string | null;
  moderatedAtUtc?: string | null;
  approvedBy?: string | null;
  approvedAtUtc?: string | null;
  questions: QuestionPaperQuestion[];
}

export interface MarksGridRow {
  markId?: string | null;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  rollNumber?: string | null;
  courseRegistrationId?: string | null;
  internalMarks: number;
  practicalMarks: number;
  externalMarks: number;
  graceMarks: number;
  totalMarks: number;
  maxMarks: number;
  percentage: number;
  letterGrade: string;
  gradePoints: number;
  isAbsent: boolean;
  outcome: ResultOutcome;
  status: MarksEntryStatus;
  isLocked: boolean;
  resultVersionNumber: number;
  enteredBy?: string | null;
  verifiedBy?: string | null;
  approvedBy?: string | null;
  remarks?: string | null;
}

export interface StudentSemesterResult {
  id: string;
  examCycleId: string;
  examCycleName: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  courseName: string;
  semesterName: string;
  academicYearName: string;
  gradeCardNumber: string;
  resultVersionNumber: number;
  isLatestVersion: boolean;
  totalCreditsAttempted: number;
  totalCreditsEarned: number;
  semesterGpa: number;
  cumulativeGpa: number;
  overallPercentage: number;
  overallOutcome: ResultOutcome;
  backlogSubjectsCount: number;
  publishedAtUtc: string;
  publishedBy: string;
}

export interface ExamResultVersion {
  id: string;
  examCycleId: string;
  versionNumber: number;
  triggerReason: string;
  studentsPublishedCount: number;
  passCount: number;
  failCount: number;
  averageSgpa: number;
  publishedBy: string;
  publishedAtUtc: string;
}

export interface ExamResultAuditLog {
  id: string;
  examCycleId: string;
  studentExamMarkId?: string | null;
  studentId?: string | null;
  studentName?: string | null;
  actionType: string;
  resultVersionNumber: number;
  previousValueJson?: string | null;
  newValueJson?: string | null;
  reason: string;
  performedBy: string;
  performedAtUtc: string;
}

export interface RevaluationRequest {
  id: string;
  examCycleId: string;
  examCycleName: string;
  studentExamMarkId: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  subjectCode: string;
  subjectName: string;
  requestNumber: string;
  originalTotalMarks: number;
  revisedTotalMarks?: number | null;
  reason: string;
  status: RevaluationStatus;
  requestedBy: string;
  reviewedBy?: string | null;
  reviewedAtUtc?: string | null;
  reviewerNotes?: string | null;
  createdAtUtc: string;
}

export interface StudentBacklog {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  originalExamCycleId: string;
  originalExamCycleName: string;
  supplementaryExamCycleId?: string | null;
  supplementaryExamCycleName?: string | null;
  attemptCount: number;
  status: BacklogStatus;
  clearedAtUtc?: string | null;
}

export interface GradeCardSubjectLine {
  markId: string;
  subjectCode: string;
  subjectName: string;
  credits: number;
  internalMarks: number;
  practicalMarks: number;
  externalMarks: number;
  totalMarks: number;
  maxMarks: number;
  percentage: number;
  letterGrade: string;
  gradePoints: number;
  outcome: ResultOutcome;
}

export interface PrintableGradeCard {
  header: StudentSemesterResult;
  collegeName: string;
  subjects: GradeCardSubjectLine[];
}

export interface StudentTranscript {
  studentId: string;
  studentIdNumber: string;
  fullName: string;
  collegeName: string;
  courseName: string;
  branchName?: string | null;
  cumulativeGpa: number;
  totalCreditsAttempted: number;
  totalCreditsEarned: number;
  activeBacklogsCount: number;
  gradeCards: PrintableGradeCard[];
  backlogs: StudentBacklog[];
}

export interface GradeDistributionSlice {
  letterGrade: string;
  count: number;
}

export interface SubjectExamPerformance {
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  totalAppeared: number;
  passedCount: number;
  failedCount: number;
  absentCount: number;
  passPercentage: number;
  averagePercentage: number;
}

export interface ExamAnalytics {
  collegeId: string;
  collegeName: string;
  totalExamCycles: number;
  publishedCyclesCount: number;
  scheduledSlotsCount: number;
  questionBankCount: number;
  hallTicketsIssuedCount: number;
  pendingRevaluationsCount: number;
  openBacklogsCount: number;
  overallPassPercentage: number;
  averageCgpa: number;
  gradeDistribution: GradeDistributionSlice[];
  bySubject: SubjectExamPerformance[];
}
