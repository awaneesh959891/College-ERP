export type ParentMeetingStatus = 'Requested' | 'Confirmed' | 'Rescheduled' | 'Completed' | 'Cancelled';
export type ParentCommunicationStatus = 'Open' | 'Replied' | 'Resolved';

export type StudentServiceType =
  | 'BonafideCertificate'
  | 'TransferCertificate'
  | 'MigrationCertificate'
  | 'NoDuesClearance'
  | 'DocumentVerification';

export type ServiceRequestStatus = 'Submitted' | 'InReview' | 'Approved' | 'Rejected' | 'Completed' | 'Cancelled';
export type ApprovalStepDecision = 'Pending' | 'Approved' | 'Rejected' | 'ReturnedForClarification';

export type GrievanceCategory =
  | 'Academic'
  | 'Examination'
  | 'FinanceAndFees'
  | 'Hostel'
  | 'Transport'
  | 'HarassmentOrConduct'
  | 'Infrastructure'
  | 'Other';

export type GrievancePriority = 'Low' | 'Medium' | 'High' | 'Urgent';
export type GrievanceStatus = 'Open' | 'UnderInvestigation' | 'Escalated' | 'Resolved' | 'Closed';

export type HelpdeskTicketCategory =
  | 'ItSupport'
  | 'PortalAccess'
  | 'IdCard'
  | 'Certificates'
  | 'FeesAndBilling'
  | 'Library'
  | 'General';

export type HelpdeskTicketStatus = 'Open' | 'InProgress' | 'WaitingOnStudent' | 'Resolved' | 'Closed';
export type DocumentVerificationStatus = 'Pending' | 'Verified' | 'Rejected';

export interface ParentStudentLinkDto {
  id: string;
  parentUserId: string;
  parentEmail: string;
  parentName: string;
  studentId: string;
  studentIdNumber: string;
  studentFullName: string;
  courseName: string;
  relationship: string;
  attendancePercentage: number;
  cumulativeGpa: number;
  canViewAcademics: boolean;
  canPayFees: boolean;
  canRequestMeetings: boolean;
  isActive: boolean;
}

export interface LinkParentStudentRequest {
  collegeId?: string | null;
  parentUserId?: string | null;
  parentEmail: string;
  parentName: string;
  studentId: string;
  relationship: string;
  canViewAcademics: boolean;
  canPayFees: boolean;
  canRequestMeetings: boolean;
}

export interface ParentAttendanceOverviewDto {
  overallPercentage: number;
  totalSessions: number;
  presentSessions: number;
  lateSessions: number;
  absentSessions: number;
  excusedSessions: number;
  shortageAlertsCount: number;
}

export interface ParentAcademicResultDto {
  subjectCode: string;
  subjectName: string;
  credits: number;
  internalMarks?: number | null;
  externalMarks?: number | null;
  totalMarks?: number | null;
  letterGrade?: string | null;
  gradePoints?: number | null;
  source: string;
}

export interface ParentSemesterProgressDto {
  label: string;
  gpa?: number | null;
  attendancePercentage?: number | null;
  totalCredits: number;
}

export interface ParentFeeDueItemDto {
  id: string;
  sourceType: 'Invoice' | 'FeeItem';
  titleOrNumber: string;
  currencyCode: string;
  dueDate: string;
  totalAmount: number;
  paidAmount: number;
  balanceAmount: number;
  status: string;
}

export interface ParentFeePaymentHistoryDto {
  id: string;
  referenceNumber: string;
  receiptNumber: string;
  amount: number;
  currencyCode: string;
  channelOrMethod: string;
  paidAtUtc: string;
  status: string;
}

export interface ParentTimetableItemDto {
  dayOfWeek: string;
  startTime: string;
  endTime: string;
  subjectName: string;
  facultyName: string;
  roomLabel: string;
  sessionType: string;
}

export interface ParentAnnouncementDto {
  id: string;
  title: string;
  content: string;
  category: string;
  isPinned: boolean;
  publishedAtUtc: string;
}

export interface ParentNotificationItemDto {
  id: string;
  title: string;
  body: string;
  channel: string;
  createdAtUtc: string;
  isRead: boolean;
}

export interface ParentFacultyOptionDto {
  id: string;
  fullName: string;
  designation: string;
}

export interface ParentFacultyMessageDto {
  id: string;
  studentId: string;
  studentName: string;
  facultyId?: string | null;
  facultyName: string;
  parentName: string;
  subject: string;
  messageBody: string;
  facultyReply?: string | null;
  repliedBy?: string | null;
  repliedAtUtc?: string | null;
  status: ParentCommunicationStatus;
  sentAtUtc: string;
}

export interface ParentMeetingRequestDto {
  id: string;
  studentId: string;
  studentName: string;
  facultyId?: string | null;
  facultyName: string;
  parentName: string;
  topic: string;
  notes?: string | null;
  preferredDateTimeUtc: string;
  confirmedDateTimeUtc?: string | null;
  meetingMode: string;
  meetingLocationOrLink?: string | null;
  status: ParentMeetingStatus;
  responseNotes?: string | null;
  respondedBy?: string | null;
  respondedAtUtc?: string | null;
}

export interface ParentFeePaymentReceiptDto {
  paymentId: string;
  studentId: string;
  referenceNumber: string;
  receiptNumber: string;
  amountPaid: number;
  currencyCode: string;
  paymentMethodSummary: string;
  remainingStudentBalance: number;
  paidAtUtc: string;
}

export interface ParentPortalDashboardDto {
  hasLinkedStudents: boolean;
  emptyStateMessage?: string | null;
  collegeName: string;
  linkedStudents: ParentStudentLinkDto[];
  activeStudent?: ParentStudentLinkDto | null;
  attendanceOverview?: ParentAttendanceOverviewDto | null;
  academicResults: ParentAcademicResultDto[];
  progressTrend: ParentSemesterProgressDto[];
  feeDues: ParentFeeDueItemDto[];
  feePayments: ParentFeePaymentHistoryDto[];
  totalOutstandingFees: number;
  timetable: ParentTimetableItemDto[];
  announcements: ParentAnnouncementDto[];
  notifications: ParentNotificationItemDto[];
  availableFaculty: ParentFacultyOptionDto[];
  facultyMessages: ParentFacultyMessageDto[];
  meetingRequests: ParentMeetingRequestDto[];
}

export interface ServiceApprovalChainStepInput {
  stepOrder: number;
  stepName: string;
  approverRole: string;
  departmentLabel: string;
  slaHours: number;
  isMandatory: boolean;
}

export interface ServiceApprovalChainStepDto extends ServiceApprovalChainStepInput {
  id: string;
}

export interface ServiceApprovalChainDto {
  id: string;
  code: string;
  name: string;
  serviceType: StudentServiceType;
  description?: string | null;
  isDefault: boolean;
  isActive: boolean;
  steps: ServiceApprovalChainStepDto[];
}

export interface ServiceRequestApprovalStepDto {
  id: string;
  stepOrder: number;
  stepName: string;
  requiredRole: string;
  departmentLabel: string;
  decision: ApprovalStepDecision;
  decidedByName?: string | null;
  decidedByRole?: string | null;
  remarks?: string | null;
  decidedAtUtc?: string | null;
}

export interface StudentServiceRequestDto {
  id: string;
  requestNumber: string;
  studentId: string;
  studentName: string;
  studentIdNumber: string;
  serviceType: StudentServiceType;
  approvalChainId: string;
  approvalChainName: string;
  purpose: string;
  additionalDetails?: string | null;
  targetInstitutionName?: string | null;
  documentReferenceName?: string | null;
  documentReferenceUrl?: string | null;
  status: ServiceRequestStatus;
  currentStepOrder: number;
  totalSteps: number;
  submittedAtUtc: string;
  completedAtUtc?: string | null;
  issuedCertificateId?: string | null;
  verificationStatus: DocumentVerificationStatus;
  verificationNotes?: string | null;
  verifiedBy?: string | null;
  verifiedAtUtc?: string | null;
  approvalSteps: ServiceRequestApprovalStepDto[];
}

export interface ServiceApprovalAuditLogDto {
  id: string;
  serviceRequestId: string;
  requestNumber: string;
  stepOrder: number;
  stepName: string;
  action: string;
  actorEmail: string;
  actorRole: string;
  previousStatus: ServiceRequestStatus;
  newStatus: ServiceRequestStatus;
  remarks?: string | null;
  occurredAtUtc: string;
}

export interface VerifiableCertificateDto {
  id: string;
  serviceRequestId?: string | null;
  studentId: string;
  certificateType: StudentServiceType;
  certificateNumber: string;
  verificationCode: string;
  qrPayloadUrl: string;
  digitalSignatureHash: string;
  studentFullName: string;
  studentIdNumber: string;
  courseName: string;
  collegeName: string;
  summaryText: string;
  issuedBy: string;
  issuedAtUtc: string;
  expiresAtUtc?: string | null;
  isRevoked: boolean;
  revocationReason?: string | null;
  revokedAtUtc?: string | null;
  integrityValid: boolean;
}

export interface PublicCertificateVerificationDto {
  found: boolean;
  isValid: boolean;
  statusLabel: string;
  verificationMessage?: string | null;
  certificateNumber?: string | null;
  verificationCode?: string | null;
  certificateType?: StudentServiceType | null;
  studentFullName?: string | null;
  studentIdNumber?: string | null;
  courseName?: string | null;
  collegeName?: string | null;
  summaryText?: string | null;
  issuedBy?: string | null;
  issuedAtUtc?: string | null;
  expiresAtUtc?: string | null;
  isRevoked: boolean;
  revocationReason?: string | null;
  digitalSignatureHash?: string | null;
}

export interface StudentGrievanceDto {
  id: string;
  grievanceNumber: string;
  studentId: string;
  studentDisplayName: string;
  isAnonymous: boolean;
  category: GrievanceCategory;
  priority: GrievancePriority;
  subject: string;
  description: string;
  status: GrievanceStatus;
  assignedToName?: string | null;
  escalationLevel: number;
  resolutionNotes?: string | null;
  resolvedBy?: string | null;
  submittedAtUtc: string;
  resolvedAtUtc?: string | null;
}

export interface HelpdeskTicketCommentDto {
  id: string;
  authorName: string;
  authorRole: string;
  isInternalNote: boolean;
  body: string;
  createdAtUtc: string;
}

export interface HelpdeskTicketDto {
  id: string;
  ticketNumber: string;
  studentId?: string | null;
  requesterName: string;
  category: HelpdeskTicketCategory;
  priority: GrievancePriority;
  subject: string;
  description: string;
  status: HelpdeskTicketStatus;
  assignedToName?: string | null;
  resolutionSummary?: string | null;
  openedAtUtc: string;
  resolvedAtUtc?: string | null;
  comments: HelpdeskTicketCommentDto[];
}

export interface StudentServicesSummaryDto {
  collegeName: string;
  totalServiceRequests: number;
  pendingApprovalRequests: number;
  completedRequests: number;
  issuedCertificatesCount: number;
  openGrievancesCount: number;
  openHelpdeskTicketsCount: number;
}
