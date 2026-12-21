export type StudentStatus =
  | 'Active'
  | 'OnLeave'
  | 'Suspended'
  | 'Withdrawn'
  | 'TransferredOut'
  | 'Alumni';

export type StudentGender =
  | 'Unspecified'
  | 'Female'
  | 'Male'
  | 'NonBinary'
  | 'PreferNotToSay';

export type GuardianRelationship =
  | 'Father'
  | 'Mother'
  | 'LegalGuardian'
  | 'Spouse'
  | 'Sibling'
  | 'Other';

export type StudentDocumentStatus = 'Pending' | 'Verified' | 'Rejected' | 'Expired';
export type IdCardStatus = 'Active' | 'Reissued' | 'Lost' | 'Revoked' | 'Expired';
export type RegistrationStatus = 'Pending' | 'Registered' | 'Approved' | 'Dropped' | 'Completed';

export type LifecycleActionType =
  | 'Enrolled'
  | 'Promoted'
  | 'BranchTransferred'
  | 'CollegeTransferred'
  | 'Suspended'
  | 'Reinstated'
  | 'Withdrawn'
  | 'AlumniConverted'
  | 'SectionChanged';

export type DisciplinarySeverity = 'Minor' | 'Moderate' | 'Major' | 'Critical';
export type DisciplinaryStatus =
  | 'Open'
  | 'UnderInvestigation'
  | 'ActionTaken'
  | 'Resolved'
  | 'Appealed'
  | 'Dismissed';

export type StudentRequestCategory =
  | 'BonafideCertificate'
  | 'TransferCertificate'
  | 'Transcript'
  | 'IdCardReissue'
  | 'BranchTransfer'
  | 'LeaveOfAbsence'
  | 'FeeInstallment'
  | 'HostelOrTransport'
  | 'AcademicSupport'
  | 'GeneralSupport';

export type StudentRequestPriority = 'Low' | 'Normal' | 'High' | 'Urgent';
export type StudentRequestStatus =
  | 'Submitted'
  | 'InReview'
  | 'Approved'
  | 'Completed'
  | 'Rejected'
  | 'Cancelled';

export type CertificateType =
  | 'Bonafide'
  | 'TransferCertificate'
  | 'CharacterCertificate'
  | 'StudyCertificate'
  | 'ProvisionalDegree'
  | 'CourseCompletion'
  | 'MigrationCertificate'
  | 'Custom';

export type CertificateStatus = 'Issued' | 'Revoked';
export type CommunicationChannel = 'Email' | 'Sms' | 'PortalNotification' | 'InPerson' | 'Phone';
export type StudentFeeStatus = 'Pending' | 'PartiallyPaid' | 'Paid' | 'Overdue' | 'Waived';
export type AssignmentSubmissionStatus = 'Assigned' | 'Submitted' | 'Graded' | 'Late' | 'Missing';
export type LibraryLoanStatus = 'Issued' | 'Returned' | 'Overdue' | 'Lost';

export interface StudentListItem {
  id: string;
  tenantId: string;
  studentIdNumber: string;
  rollNumber?: string | null;
  fullName: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  academicYearId: string;
  academicYearName: string;
  currentSemesterId?: string | null;
  semesterName?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  currentYearOfStudy: number;
  batchLabel: string;
  cumulativeGpa: number;
  attendancePercentage: number;
  totalCreditsEarned: number;
  status: StudentStatus;
  isHostelResident: boolean;
  usesTransport: boolean;
  userId?: string | null;
  admissionDate: string;
}

export interface StudentGuardian {
  id: string;
  fullName: string;
  relationship: GuardianRelationship;
  phoneNumber: string;
  email?: string | null;
  occupation?: string | null;
  address?: string | null;
  isPrimaryGuardian: boolean;
  receivesPortalNotifications: boolean;
}

export interface StudentEmergencyContact {
  id: string;
  contactName: string;
  relationship: string;
  primaryPhone: string;
  secondaryPhone?: string | null;
  email?: string | null;
  address?: string | null;
  priorityOrder: number;
}

export interface StudentAcademicHistory {
  id: string;
  qualificationLevel: string;
  institutionName: string;
  boardOrUniversity?: string | null;
  passingYear: number;
  percentageOrGpa?: number | null;
  gradeOrDivision?: string | null;
  rollOrRegistrationNumber?: string | null;
  remarks?: string | null;
}

export interface StudentDocument {
  id: string;
  documentCategory: string;
  documentName: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: StudentDocumentStatus;
  verificationNotes?: string | null;
  verifiedBy?: string | null;
  verifiedAtUtc?: string | null;
  expiresOn?: string | null;
  createdAtUtc: string;
}

export interface StudentIdCard {
  id: string;
  cardNumber: string;
  qrPayload: string;
  issuedOn: string;
  validUntil: string;
  status: IdCardStatus;
  reason?: string | null;
  issuedBy?: string | null;
}

export interface StudentDetail {
  id: string;
  tenantId: string;
  userId?: string | null;
  linkedUserEmail?: string | null;
  admissionApplicationId?: string | null;
  studentIdNumber: string;
  rollNumber?: string | null;
  firstName: string;
  middleName?: string | null;
  lastName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  alternatePhone?: string | null;
  dateOfBirth: string;
  gender: StudentGender;
  bloodGroup?: string | null;
  nationality: string;
  reservationCategory?: string | null;
  photoUrl?: string | null;
  addressLine1: string;
  addressLine2?: string | null;
  city: string;
  state: string;
  country: string;
  postalCode?: string | null;
  campusId?: string | null;
  campusName?: string | null;
  departmentId?: string | null;
  departmentName?: string | null;
  academicProgramId?: string | null;
  academicProgramName?: string | null;
  courseId: string;
  courseName: string;
  branchId?: string | null;
  branchName?: string | null;
  academicYearId: string;
  academicYearName: string;
  currentSemesterId?: string | null;
  semesterName?: string | null;
  sectionId?: string | null;
  sectionName?: string | null;
  currentYearOfStudy: number;
  batchLabel: string;
  admissionDate: string;
  expectedGraduationDate?: string | null;
  enrollmentType: string;
  cumulativeGpa: number;
  attendancePercentage: number;
  totalCreditsEarned: number;
  status: StudentStatus;
  statusReason?: string | null;
  statusChangedAtUtc?: string | null;
  suspendedUntilUtc?: string | null;
  withdrawalDate?: string | null;
  alumniGraduationDate?: string | null;
  alumniEmail?: string | null;
  currentEmployer?: string | null;
  transferredToCollegeName?: string | null;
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
  guardians: StudentGuardian[];
  emergencyContacts: StudentEmergencyContact[];
  academicHistories: StudentAcademicHistory[];
  documents: StudentDocument[];
  idCards: StudentIdCard[];
}

export interface StudentAnalytics {
  collegeId: string;
  collegeName: string;
  totalStudents: number;
  activeStudents: number;
  suspendedStudents: number;
  withdrawnOrTransferredStudents: number;
  alumniStudents: number;
  hostelResidents: number;
  transportUsers: number;
  openRequestsCount: number;
  openDisciplinaryCount: number;
  averageAttendancePercentage: number;
  averageGpa: number;
  byStatus: { status: StudentStatus; label: string; count: number }[];
  byCourse: { courseId: string; courseName: string; count: number }[];
  byYear: { yearOfStudy: number; label: string; count: number }[];
}

export interface StudentSemesterRegistration {
  id: string;
  studentId: string;
  academicYearId: string;
  academicYearName: string;
  semesterId: string;
  semesterName: string;
  sectionId?: string | null;
  sectionName?: string | null;
  yearOfStudy: number;
  status: RegistrationStatus;
  totalCredits: number;
  semesterGpa?: number | null;
  attendancePercentage?: number | null;
  registeredAtUtc: string;
  remarks?: string | null;
}

export interface StudentCourseRegistration {
  id: string;
  studentId: string;
  academicYearId: string;
  academicYearName: string;
  semesterId: string;
  semesterName: string;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
  sectionId?: string | null;
  sectionName?: string | null;
  credits: number;
  status: RegistrationStatus;
  isRepeatAttempt: boolean;
  attendancePercentage?: number | null;
  internalMarks?: number | null;
  externalMarks?: number | null;
  totalMarks?: number | null;
  letterGrade?: string | null;
  gradePoints?: number | null;
  registeredAtUtc: string;
}

export interface StudentLifecycleEvent {
  id: string;
  studentId: string;
  actionType: LifecycleActionType;
  title: string;
  details: string;
  previousState?: string | null;
  newState?: string | null;
  performedBy: string;
  occurredAtUtc: string;
}

export interface BatchPromoteResult {
  promotedCount: number;
  skippedCount: number;
  messages: string[];
}

export interface StudentDisciplinaryRecord {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  incidentCode: string;
  title: string;
  description: string;
  incidentDate: string;
  severity: DisciplinarySeverity;
  status: DisciplinaryStatus;
  actionTaken?: string | null;
  reportedBy: string;
  resolvedBy?: string | null;
  resolvedAtUtc?: string | null;
}

export interface StudentRequestItem {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  requestNumber: string;
  category: StudentRequestCategory;
  priority: StudentRequestPriority;
  subject: string;
  description: string;
  status: StudentRequestStatus;
  resolutionNotes?: string | null;
  assignedTo?: string | null;
  submittedAtUtc: string;
  resolvedAtUtc?: string | null;
}

export interface StudentCertificate {
  id: string;
  studentId: string;
  studentIdNumber: string;
  studentName: string;
  certificateNumber: string;
  certificateType: CertificateType;
  title: string;
  purpose: string;
  renderedBody: string;
  verificationCode: string;
  status: CertificateStatus;
  issuedDate: string;
  issuedBy: string;
  revocationReason?: string | null;
  revokedAtUtc?: string | null;
}

export interface StudentCommunication {
  id: string;
  studentId: string;
  channel: CommunicationChannel;
  subject: string;
  messageBody: string;
  recipientAddress: string;
  sentBy: string;
  sentAtUtc: string;
  isRead: boolean;
  readAtUtc?: string | null;
}

export interface StudentTimetableEntry {
  id: string;
  courseId: string;
  branchId?: string | null;
  sectionId?: string | null;
  semesterId?: string | null;
  subjectId?: string | null;
  subjectName: string;
  facultyName: string;
  roomLabel?: string | null;
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  sessionType: string;
}

export interface StudentExamSchedule {
  id: string;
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
}

export interface StudentAssignment {
  id: string;
  studentId: string;
  subjectId?: string | null;
  subjectName: string;
  title: string;
  description: string;
  dueAtUtc: string;
  maxScore: number;
  status: AssignmentSubmissionStatus;
  submittedAtUtc?: string | null;
  submissionNotes?: string | null;
  score?: number | null;
  feedback?: string | null;
}

export interface StudentFeeItem {
  id: string;
  studentId: string;
  feeCode: string;
  title: string;
  category: string;
  amount: number;
  paidAmount: number;
  balanceAmount: number;
  currencyCode: string;
  dueDate: string;
  status: StudentFeeStatus;
}

export interface StudentFeePayment {
  id: string;
  studentId: string;
  feeItemId: string;
  feeTitle: string;
  receiptNumber: string;
  amount: number;
  currencyCode: string;
  paymentMethod: string;
  transactionReference: string;
  paidAtUtc: string;
  notes?: string | null;
}

export interface StudentFeeSummary {
  totalBilled: number;
  totalPaid: number;
  totalDue: number;
  currencyCode: string;
  feeItems: StudentFeeItem[];
  payments: StudentFeePayment[];
}

export interface StudentLibraryLoan {
  id: string;
  studentId: string;
  bookCode: string;
  bookTitle: string;
  author: string;
  isbn?: string | null;
  issuedDate: string;
  dueDate: string;
  returnedDate?: string | null;
  status: LibraryLoanStatus;
  fineAmount: number;
}

export interface StudentHostelDetails {
  isHostelResident: boolean;
  blockName?: string | null;
  roomNumber?: string | null;
  bedNumber?: string | null;
  wardenName?: string | null;
  wardenPhone?: string | null;
  feeStatus?: string | null;
}

export interface StudentTransportDetails {
  usesTransport: boolean;
  routeName?: string | null;
  busNumber?: string | null;
  pickupStop?: string | null;
  pickupTime?: string | null;
  driverName?: string | null;
  driverPhone?: string | null;
  passNumber?: string | null;
}

export interface StudentPortalAnnouncement {
  id: string;
  title: string;
  summary: string;
  category: string;
  priority: string;
  isPinned: boolean;
  publishedAtUtc: string;
}

export interface StudentPortalOverview {
  studentId: string;
  studentIdNumber: string;
  rollNumber?: string | null;
  fullName: string;
  email: string;
  phoneNumber: string;
  collegeName: string;
  courseName: string;
  branchName?: string | null;
  academicYearName: string;
  semesterName?: string | null;
  sectionName?: string | null;
  currentYearOfStudy: number;
  batchLabel: string;
  status: StudentStatus;
  cumulativeGpa: number;
  attendancePercentage: number;
  totalCreditsEarned: number;
  activeCoursesCount: number;
  pendingAssignmentsCount: number;
  upcomingExamsCount: number;
  pendingFeeBalance: number;
  feeCurrencyCode: string;
  activeLibraryBooksCount: number;
  unreadNotificationsCount: number;
  openRequestsCount: number;
}

export interface StudentPortalDashboard {
  hasLinkedStudentProfile: boolean;
  emptyStateMessage?: string | null;
  overview?: StudentPortalOverview | null;
  studentProfile?: StudentDetail | null;
  upcomingClasses: StudentTimetableEntry[];
  timetable: StudentTimetableEntry[];
  examSchedules: StudentExamSchedule[];
  courseResults: StudentCourseRegistration[];
  semesterRegistrations: StudentSemesterRegistration[];
  assignments: StudentAssignment[];
  fees?: StudentFeeSummary | null;
  notifications: StudentCommunication[];
  announcements: StudentPortalAnnouncement[];
  documents: StudentDocument[];
  certificates: StudentCertificate[];
  libraryLoans: StudentLibraryLoan[];
  hostel?: StudentHostelDetails | null;
  transport?: StudentTransportDetails | null;
  supportRequests: StudentRequestItem[];
}

export interface StudentFilter {
  collegeId?: string | null;
  status?: StudentStatus | null;
  courseId?: string | null;
  branchId?: string | null;
  academicYearId?: string | null;
  yearOfStudy?: number | null;
  searchTerm?: string;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
  pageNumber?: number;
  pageSize?: number;
}
